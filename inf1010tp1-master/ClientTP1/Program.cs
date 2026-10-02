using System.Net.Sockets;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;

if(args.Length<1){Console.WriteLine("Usage : client chemin/server-certificate.pem [port]");return;}
try {
    using var expected=X509Certificate2.CreateFromPem(File.ReadAllText(args[0]));
    using var client=new TcpClient();await client.ConnectAsync("localhost",args.Length>1?int.Parse(args[1]):11000);
    using var tls=new SslStream(client.GetStream(),false,(_,certificate,_,errors)=>
        certificate!=null && (errors & SslPolicyErrors.RemoteCertificateNameMismatch)==0
        && CryptographicOperations.FixedTimeEquals(SHA256.HashData(certificate.GetRawCertData()),SHA256.HashData(expected.RawData)));
    await tls.AuthenticateAsClientAsync("localhost");
    using var reader=new StreamReader(tls,new UTF8Encoding(false,true));
    using var writer=new StreamWriter(tls,new UTF8Encoding(false)){AutoFlush=true};
    Console.WriteLine("Nom :");string? nom=Console.ReadLine();if(nom==null)return;
    Console.WriteLine("Mot de passe :");string? password=ReadPassword();if(password==null)return;
    await writer.WriteLineAsync(JsonSerializer.Serialize(new{command="login",username=nom,password}));
    string? response=await Protocol.ReadLine(reader);if(response==null)return;PrintResponse(response);
    using(var login=JsonDocument.Parse(response))if(!login.RootElement.GetProperty("ok").GetBoolean())return;
    while(true) {
        Console.WriteLine("1 Catégorie | 2 Membres | 3 Rechercher | 4 Ajouter | 5 Supprimer | 6 Modifier | 7 Bloquer | 8 Débloquer | 9 Quitter | 10 Domaine");
        var choice=Console.ReadLine();if(choice==null)break;
        object request;
        switch(choice) {
            case "1":Console.WriteLine("Etudiant, Professeur ou Auxiliaire :");request=new{command="category",value=Console.ReadLine()};break;
            case "2":request=new{command="list"};break;
            case "3":case "5":case "7":case "8":
                Console.WriteLine("Nom :");request=new{command=choice=="3"?"search":choice=="5"?"delete":choice=="7"?"block":"unblock",username=Console.ReadLine()};break;
            case "4":case "6":
                Console.WriteLine("JSON du membre (Nom, Prenom, Categorie 0-2, DomaineActivite 0-2, Mdp pour ajout) :");
                var memberLine=Console.ReadLine();if(memberLine==null)return;
                try {using var m=JsonDocument.Parse(memberLine);request=new{command=choice=="4"?"add":"update",username=m.RootElement.GetProperty("Nom").GetString(),member=m.RootElement.Clone()};}
                catch(Exception e)when(e is JsonException || e is KeyNotFoundException){Console.WriteLine("JSON invalide.");continue;}break;
            case "10":Console.WriteLine("Informatique, Mathematiques ou Physique :");request=new{command="domain",value=Console.ReadLine()};break;
            case "9":request=new{command="quit"};break;
            default:Console.WriteLine("Choix invalide.");continue;
        }
        await writer.WriteLineAsync(JsonSerializer.Serialize(request));response=await Protocol.ReadLine(reader);if(response==null)break;PrintResponse(response);if(choice=="9")break;
    }
} catch(Exception e)when(e is IOException || e is SocketException || e is System.Security.Authentication.AuthenticationException || e is FormatException || e is System.Security.Cryptography.CryptographicException) {Console.Error.WriteLine("Connexion impossible : "+e.Message);Environment.ExitCode=1;}

void PrintResponse(string text) {
    using var parsed=JsonDocument.Parse(text);
    Console.WriteLine(JsonSerializer.Serialize(parsed.RootElement,new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}));
}

string? ReadPassword() {
    if(Console.IsInputRedirected)return Console.ReadLine();
    var text=new StringBuilder();
    while(true) {
        var key=Console.ReadKey(true);
        if(key.Key==ConsoleKey.Enter){Console.WriteLine();return text.ToString();}
        if(key.Key==ConsoleKey.Backspace){if(text.Length>0)text.Length--;}
        else if(!char.IsControl(key.KeyChar) && text.Length<256)text.Append(key.KeyChar);
    }
}
