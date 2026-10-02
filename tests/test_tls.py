"""Integration tests over real TLS sockets; no external services or emails."""
import concurrent.futures, json, os, pathlib, shutil, socket, ssl, subprocess, tempfile, time
ROOT=pathlib.Path(__file__).resolve().parents[1]
DOTNET=os.environ.get('DOTNET','dotnet')
SERVER=ROOT/'inf1010tp1-master/ServeurTP1/bin/Debug/net8.0/ServeurTP1.dll'
CLIENT=ROOT/'inf1010tp1-master/ClientTP1/bin/Debug/net8.0/ClientTP1.dll'
password='Local-test-password-42'
with tempfile.TemporaryDirectory() as data:
    with socket.socket() as reserve:
        reserve.bind(('127.0.0.1',0));port=reserve.getsockname()[1]
    env=dict(os.environ,PROJECT_DATA_DIR=data,SERVER_PORT=str(port),ADMIN_PASSWORD=password)
    process=subprocess.Popen([DOTNET,str(SERVER)],env=env,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True)
    cert=pathlib.Path(data)/'server-certificate.pem'
    try:
        for _ in range(100):
            if cert.exists():
                try:
                    with socket.create_connection(('127.0.0.1',port),timeout=.2):break
                except OSError:pass
            if process.poll() is not None:raise AssertionError('Serveur arrêté : '+process.stderr.read())
            time.sleep(.05)
        else:raise AssertionError('Serveur non prêt')
        ctx=ssl.create_default_context(cafile=str(cert))
        def connect():
            s=ctx.wrap_socket(socket.create_connection(('127.0.0.1',port),timeout=5),server_hostname='localhost');s.settimeout(10)
            return s,s.makefile('rwb')
        def request(f,command,**fields):
            f.write((json.dumps(dict(command=command,**fields),ensure_ascii=False)+'\n').encode());f.flush()
            line=f.readline();assert line,'Réponse absente';return json.loads(line)
        s,f=connect()
        assert not request(f,'list')['ok']
        assert not request(f,'login',username='admin',password='bad')['ok']
        assert request(f,'login',username='admin',password=password)['ok']
        member=dict(Nom='étudiant',Prenom='Élodie',Categorie=0,DomaineActivite=0,Mdp='Member-password-42',Courriel='elodie@example.test')
        assert request(f,'add',member=member)['ok']
        assert not request(f,'add',member=member)['ok']
        # A message deliberately split across TCP writes.
        raw=(json.dumps(dict(command='search',username='étudiant'),ensure_ascii=False)+'\n').encode()
        s.sendall(raw[:4]);s.sendall(raw[4:]);response=json.loads(f.readline())
        assert response['member']['Prenom']=='Élodie' and 'Mdp' not in response['member']
        # Two messages in one TCP write.
        s.sendall(b'{"command":"list"}\n{"command":"category","value":"Etudiant"}\n')
        assert json.loads(f.readline())['ok'];assert any(m['Nom']=='étudiant' for m in json.loads(f.readline())['members'])
        user,uf=connect();assert request(uf,'login',username='étudiant',password='Member-password-42')['ok']
        assert not request(uf,'delete',username='admin')['ok']
        assert request(f,'update',username='étudiant',member=dict(Prenom='Élodie modifiée',Courriel='updated@example.test'))['ok']
        assert request(f,'block',username='étudiant')['ok'];assert not request(uf,'list')['ok']
        assert request(f,'unblock',username='étudiant')['ok']
        uf.close();user.close()
        def concurrent_read(_):
            sock,stream=connect()
            try:
                assert request(stream,'login',username='admin',password=password)['ok']
                assert request(stream,'list')['ok']
            finally:stream.close();sock.close()
        with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool:list(pool.map(concurrent_read,range(12)))
        # Exercise the real console client too.
        r=subprocess.run([DOTNET,str(CLIENT),str(cert),str(port)],input='admin\n'+password+'\n2\n9\n',capture_output=True,text=True,timeout=15)
        assert r.returncode==0 and 'Connexion réussie' in r.stdout and 'Déconnexion' in r.stdout,r.stderr
        assert request(f,'delete',username='étudiant')['ok']
        f.close();s.close()
        stored=(pathlib.Path(data)/'membres.json').read_text()
        assert password not in stored and 'pbkdf2$210000$' in stored
        process.terminate();process.wait(timeout=5)
        # Persistence and certificate reuse after restarting.
        process=subprocess.Popen([DOTNET,str(SERVER)],env=env,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True)
        for _ in range(50):
            try:s,f=connect();break
            except OSError:time.sleep(.05)
        else:raise AssertionError('Redémarrage impossible')
        assert request(f,'login',username='admin',password=password)['ok']
        assert len(request(f,'list')['members'])==1
        f.close();s.close()
        print('TLS, client réel, Unicode, fragmentation TCP, CRUD, autorisations, concurrence et persistance : OK')
    finally:
        process.terminate()
        try:process.wait(timeout=5)
        except subprocess.TimeoutExpired:process.kill();process.wait()
