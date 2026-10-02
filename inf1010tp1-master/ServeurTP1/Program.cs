using ServeurTP1;
using System.Net;
using System.Net.Sockets;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;

var directory=Environment.GetEnvironmentVariable("PROJECT_DATA_DIR") ?? Path.Combine(AppContext.BaseDirectory,"data");
var services=new Services(directory);
string certFile=Path.Combine(directory,"server.pfx"),publicFile=Path.Combine(directory,"server-certificate.pem");
X509Certificate2 cert;
if(File.Exists(certFile))cert=new X509Certificate2(certFile);
else {
    using var rsa=RSA.Create(2048);
    var request=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
    var names=new SubjectAlternativeNameBuilder();names.AddDnsName("localhost");names.AddIpAddress(IPAddress.Loopback);
    request.CertificateExtensions.Add(names.Build());
    request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature|X509KeyUsageFlags.KeyEncipherment,true));
    cert=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1),DateTimeOffset.UtcNow.AddYears(1));
    File.WriteAllBytes(certFile,cert.Export(X509ContentType.Pfx));
    if(!OperatingSystem.IsWindows())File.SetUnixFileMode(certFile,UnixFileMode.UserRead|UnixFileMode.UserWrite);
}
File.WriteAllText(publicFile,cert.ExportCertificatePem());
int port=int.TryParse(Environment.GetEnvironmentVariable("SERVER_PORT"),out var parsed)?parsed:11000;
var listener=new TcpListener(IPAddress.Loopback,port);listener.Start();
Console.WriteLine($"Serveur TLS local prêt sur localhost:{port}. Certificat public : {publicFile}");
var slots=new SemaphoreSlim(20);
while(true) {await slots.WaitAsync();var client=await listener.AcceptTcpClientAsync();_ = Handle(client);}

object View(Membre m)=>new {m.Nom,m.Prenom,m.Categorie,m.Matricule,m.Courriel,m.Telephone,m.DomaineActivite,m.ListeRouge};
async Task Handle(TcpClient client)
{
    using(client) {
        try {
            using var tls=new SslStream(client.GetStream(),false);
            await tls.AuthenticateAsServerAsync(new SslServerAuthenticationOptions{ServerCertificate=cert}).WaitAsync(TimeSpan.FromSeconds(15));
            using var reader=new StreamReader(tls,new UTF8Encoding(false,true));
            using var writer=new StreamWriter(tls,new UTF8Encoding(false)){AutoFlush=true};
            string? session=null;int failures=0;
            while(true) {
                string? line=await Protocol.ReadLine(reader).WaitAsync(TimeSpan.FromMinutes(5));if(line==null)break;
                object response;
                try {
                    var r=JsonSerializer.Deserialize<Request>(line)??throw new ArgumentException("Requête vide");
                    if(r.Command=="quit"){await writer.WriteLineAsync(JsonSerializer.Serialize(new{ok=true,message="Déconnexion"}));break;}
                    if(r.Command=="login") {
                        var m=services.Authentifier(r.Username,r.Password);session=m?.Nom;
                        response=new{ok=m!=null,message=m!=null?"Connexion réussie":"Identifiants invalides"};
                        if(m==null)failures++;else failures=0;
                    } else {
                        var current=session==null?null:services.RechercherMembreParNom(session);
                        if(current==null || current.ListeRouge)throw new ArgumentException("Connexion requise");
                        if(new[]{"add","delete","update","block","unblock"}.Contains(r.Command) && !current.Admin)throw new ArgumentException("Accès administrateur requis");
                        response=r.Command switch {
                            "list"=>new{ok=true,members=services.Tous().Select(View)},
                            "category"=>new{ok=true,members=services.RechercherMembreParCategorie(Enum.Parse<Categorie>(r.Value,true)).Select(View)},
                            "domain"=>new{ok=true,members=services.RechercherProfesseursParDomaine(Enum.Parse<Domaine>(r.Value,true)).Select(View)},
                            "search"=>new{ok=true,member=services.RechercherMembreParNom(r.Username) is Membre found?View(found):null},
                            "add"=>Add(r),
                            "delete"=>new{ok=services.SupprimerMembre(r.Username)},
                            "update"=>new{ok=services.ModifierMembre(r.Username,r.Member??throw new ArgumentException("Membre requis"))},
                            "block"=>new{ok=services.MettreSurLaListeRouge(r.Username)},
                            "unblock"=>new{ok=services.RetirerDeLaListeRouge(r.Username)},
                            _=>throw new ArgumentException("Commande inconnue")
                        };
                    }
                } catch(Exception e) when(e is JsonException || e is ArgumentException || e is InvalidOperationException || e is NullReferenceException) {response=new{ok=false,message="Requête invalide ou action non autorisée"};}
                await writer.WriteLineAsync(JsonSerializer.Serialize(response));if(failures>=5)break;
            }
        } catch(Exception e) when(e is IOException || e is System.Security.Authentication.AuthenticationException || e is TimeoutException || e is SocketException) {Console.Error.WriteLine("Connexion terminée : "+e.GetType().Name);}
        finally {slots.Release();}
    }
}
object Add(Request r){services.AjouterMembre(r.Member??throw new ArgumentException("Membre requis"));return new{ok=true};}
record Request {
    [System.Text.Json.Serialization.JsonPropertyName("command")]public string Command{get;init;}="";
    [System.Text.Json.Serialization.JsonPropertyName("username")]public string Username{get;init;}="";
    [System.Text.Json.Serialization.JsonPropertyName("password")]public string Password{get;init;}="";
    [System.Text.Json.Serialization.JsonPropertyName("value")]public string Value{get;init;}="";
    [System.Text.Json.Serialization.JsonPropertyName("member")]public Membre? Member{get;init;}
}
