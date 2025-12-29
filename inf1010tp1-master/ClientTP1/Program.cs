using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

class Client
{
    private static Socket sender;  // La variable statique 'sender' est définie ici

    // Méthode qui gère la connexion au serveur et la communication
    public void StartClient()
    {
        byte[] bytes = new byte[1024];

        try
        {
            // Set les valeurs de connexion
            IPHostEntry host = Dns.GetHostEntry("localhost");
            IPAddress ipAddress = host.AddressList[0];
            IPEndPoint remoteEndPoint = new IPEndPoint(ipAddress, 11000);

            // Créer socket 
            sender = new Socket(ipAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp);  // Utilisation de la variable statique

            try
            {
                // Connexion au serveur
                sender.Connect(remoteEndPoint);

                Console.WriteLine("Socket connecté à : " + sender.RemoteEndPoint.ToString());

                // Encoder et envoyer un message lu en console
               // byte[] msg = Encoding.ASCII.GetBytes(Console.ReadLine());

                // Todo Naviguer menu du serveur
                NaviguerMenu();
                //////////////////////////

                // Exemple simple d'envoi et réception d'un message entre le client et le serveur
                // Envoie du message
              //  int bytesSent = sender.Send(msg);

                // Réception d'un message du serveur
             //   int bytesRec = sender.Receive(bytes);
              //  Console.WriteLine("Echo serveur = " + Encoding.ASCII.GetString(bytes, 0, bytesRec));
                //////////////////////////

                // Fermer la connexion
                sender.Shutdown(SocketShutdown.Both);
                sender.Close();

            }
            catch (Exception e)
            {
                Console.WriteLine("Erreur : " + e.Message);
                Console.ReadLine();
            }

        }
        catch (Exception e)
        {
            Console.WriteLine("Erreur : " + e.Message);
            Console.ReadLine();
        }
    }

    // TODO méthode qui organise la navigation du menu que l'on reçoit du serveur et les données reçues
    static void NaviguerMenu()
    {
        byte[] bytes = new byte[4096];
        while (true)
        {
            // Réception du menu du serveur
            int bytesRec = sender.Receive(bytes);
            if (bytesRec <= 0) break;
            string menu = Encoding.UTF8.GetString(bytes, 0, bytesRec);
            Console.WriteLine(menu);

            // Demander à l'utilisateur de faire un choix
            string choix = Console.ReadLine();
            byte[] msg = Encoding.UTF8.GetBytes(choix ?? "");
            sender.Send(msg);

            // Recevoir la réponse du serveur
            while (true)
            {
                bytesRec = sender.Receive(bytes);
                if (bytesRec <= 0) return;
                string reponse = Encoding.UTF8.GetString(bytes, 0, bytesRec);
                Console.WriteLine(reponse);

                if (reponse.TrimEnd().EndsWith(":"))
                {
                    string saisie = Console.ReadLine() ?? "";
                    sender.Send(Encoding.UTF8.GetBytes(saisie));
                    continue; // rester dans la sous-boucle
                }

                // fin du sous-menu -> revenir au menu principal
                break;
            }

            // Quitter si "9"
            if (choix == "9") return;
        }
    }

    // Point d'entrée du programme
    static void Main(string[] args)
    {
        // Appel de la méthode StartClient pour démarrer l'application client
        Client client = new Client();
        client.StartClient();
    }
}
