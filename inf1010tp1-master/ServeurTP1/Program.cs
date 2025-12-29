using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ServeurTP1;

Services services = new Services(); 
void StartServer()
{
    IPHostEntry host = Dns.GetHostEntry("localhost");
    IPAddress ipAddress = host.AddressList[0];
    IPEndPoint localEndPoint = new IPEndPoint(ipAddress, 11000);

    //Créer le socket du serveur
    Socket listener = new Socket(ipAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
    listener.Bind(localEndPoint);
    //Max de 5 clients
    listener.Listen(5);

    try
    {
        while (true)
        {
            Console.WriteLine("En attente de connexion...");

            Socket handler = listener.Accept();
            Console.WriteLine("Client accepté");

            //Commencer une thread pour chaque client accepté
            ThreadStart clientThread = new ThreadStart(delegate { ThreadClient(handler); });
            Thread newThread = new Thread(clientThread);
            newThread.Start();
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine("Erreur : " + ex.Message);
    }
}

//Méthode à appeler pour chaque client en thread
void ThreadClient(Socket ClientHandler)
{
    string data = null;
    byte[] bytes = null;
    try
    {
        //Vérification que le client n'est pas sur la liste rouge avant d'accéder au menu
        if (!AuthentificationServeur(ClientHandler, services))
        {
            ClientHandler.Shutdown(SocketShutdown.Both);
            ClientHandler.Close();
            return;
        }

        while (true)
        {
            // Envoyer au client le menu et naviguer selon les choix du client
            string menu = "\nMenu principal\n" +
                          "1. lister membres par categories\n" +
                          "2. lister membres\n" +
                          "3. rechercher un membre\n" +
                          "4. Ajouter un membre\n" +
                          "5. Supprimer un membre\n" +
                          "6. Modifier un membre\n" +
                          "7. Mettre un membre sur la liste rouge\n" +
                          "8. Retirer un membre de la liste rouge\n" +
                          "9. quitter\n" +
                          "0. Retour au sous-menu\n" +
                          "entrez votre choix";
            ClientHandler.Send(Encoding.ASCII.GetBytes(menu));

            ///Exemple simple d'envoie et reception d'un message entre le client et le serveur
            //Recevoir et convertir un message reçu d'un client
            bytes = new byte[1024];
            int bytesRec = ClientHandler.Receive(bytes);
            if( bytesRec <=0) break;
           data = Encoding.ASCII.GetString(bytes, 0, bytesRec).Trim();

            Console.WriteLine("Message reçu : " + data);
            // Exécuter l'action selon le choix
            switch (data)
            {
                case "1":
                    // Lister membres par catégorie
                    ListerParCategories(ClientHandler, services);
                    break;
                case "2":
                    //  Lister professeurs par domaine
                    ListerProfesseursParDomaine(ClientHandler, services);
                    break;
                case "3":
                    //  Rechercher un membre
                    RechercherNom(ClientHandler, services);
                    break;
                case "4":
                    if (AuthentificationAdmin(ClientHandler, services))
                    {
                        // ajouter un membre
                        AjouterUnMembre(ClientHandler, services);
                    }
                    break;
                case "5":
                    if (AuthentificationAdmin(ClientHandler, services))
                    {
                        //  Supprimer un membre
                        SupprimerMembre(ClientHandler, services);
                    }
                    break;
                case "6":
                    if (AuthentificationAdmin(ClientHandler, services))
                    {
                        //  Modifier un membre
                        ModifierMenbre(ClientHandler, services);
                    }
                    break;
                case "7":
                    if (AuthentificationAdmin(ClientHandler, services))
                    {
                        //  Mettre sur liste rouge
                        MettreSurListeRouge(ClientHandler, services);
                    }
                    break;
                case "8":
                    if (AuthentificationAdmin(ClientHandler, services))
                    {
                        //  Retirer de la liste rouge
                        RetirerDeListeRouge(ClientHandler, services);
                    }
                    break;
                case "9":
                    ClientHandler.Send(Encoding.ASCII.GetBytes("Déconnexion...\n"));
                    //Fermer la connexion
                    ClientHandler.Shutdown(SocketShutdown.Both);
                    ClientHandler.Close();
                    return;
                case "0":
                    // Retour au menu précédent
                    ClientHandler.Send(Encoding.ASCII.GetBytes("Retour au sous-menu...\n"));
                    break;
                default:
                    ClientHandler.Send(Encoding.ASCII.GetBytes("Choix invalide.\n"));
                    break;
            }

            //Envoie d'un message du serveur au client
          //  byte[] msg = Encoding.ASCII.GetBytes(data);
         //   ClientHandler.Send(msg);
            /////////////////////////

            
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine("Erreur client : " + ex.Message);
    }
}


void ListerParCategories(Socket client, Services services)
{
    client.Send(Encoding.ASCII.GetBytes("Catégorie (1=Etudiant, 2=Professeur, 3=Auxiliaire) : "));
    string choix = Receive(client);
    Categorie categorie;
    switch (choix)
    {
        case "1":categorie = Categorie.Etudiant;break;
        case "2":categorie = Categorie.Professeur;break;
        case "3":categorie = Categorie.Auxiliaire;break;
        default:
            client.Send(Encoding.ASCII.GetBytes("Choix invalide.\n"));
        return;
    }
    var membres = services.RechercherMembreParCategorie(categorie);
    if (membres.Count==0)
    {
       client.Send(Encoding.ASCII.GetBytes("Aucun membre trouvé dans cette catégorie.\n")); 
    }
    else
    {
        foreach (var m in membres)
        {
          if (!m.ListeRouge)
          {
              client.Send(Encoding.ASCII.GetBytes(m.ToString() + "\n"));
          }
          else
          {
              string info = $"{m.Prenom} {m.Nom} (sur liste rouge)\n";
              client.Send(Encoding.ASCII.GetBytes(info));
          }
        }
    }
    
}
//au cas ou domaine serait une enum implementer comme celle de categorie

void RechercherNom(Socket client, Services services)
{
    client.Send(Encoding.ASCII.GetBytes("Entrez le nom recherché : "));
    byte[] data = new byte[1024];
    int rec = client.Receive(data);
    string nom = Encoding.ASCII.GetString(data, 0, rec).Trim();
    var membre = services.RechercherMembreParNom(nom);
    if (membre == null)
    {
        client.Send(Encoding.ASCII.GetBytes("Aucun membre trouvé pour ce nom\n"));
    }
    else if(!membre.ListeRouge)
    {
        client.Send(Encoding.ASCII.GetBytes(membre.ToString() + "\n"));
    }
    else
    {
        string info = $"{membre.Prenom} {membre.Nom} (sur liste rouge)\n";
        client.Send(Encoding.ASCII.GetBytes(info));
    }
}
string Receive(Socket client)
{
    byte[] buffer = new byte[1024];
    int rec = client.Receive(buffer);
    return Encoding.ASCII.GetString(buffer, 0, rec).Trim();
}
void AjouterUnMembre(Socket client, Services services)
{
    client.Send(Encoding.ASCII.GetBytes("Nom : "));
    string nom = Receive(client);

    client.Send(Encoding.ASCII.GetBytes("Prénom : "));
    string prenom = Receive(client);

    client.Send(Encoding.ASCII.GetBytes("Catégorie (1=Etudiant, 2=Professeur, 3=Auxiliaire) : "));
    string cat = Receive(client);
    Categorie categorie;
    switch (cat)
    {
        case "1": categorie = Categorie.Etudiant; break;
        case "2": categorie = Categorie.Professeur; break;
        case "3": categorie = Categorie.Auxiliaire; break;
        default:
            client.Send(Encoding.ASCII.GetBytes("Catégorie invalide.\n"));
            return;
    }
    string matricule = "", telephone = "";
    if (categorie == Categorie.Etudiant)
    {
        client.Send(Encoding.ASCII.GetBytes("Matricule : "));
        matricule = Receive(client);
    }
    else
    {
        client.Send(Encoding.ASCII.GetBytes("Téléphone : "));
        telephone = Receive(client);
    }

    client.Send(Encoding.ASCII.GetBytes("Courriel : "));
    string courriel = Receive(client);

    client.Send(Encoding.ASCII.GetBytes("Domaine (1=Informatique, 2=Mathematiques, 3=Physique) : "));
    string dom = Receive(client);
    Domaine domaine;
    switch (dom)
    {
        case "1": domaine = Domaine.Informatique; break;
        case "2": domaine = Domaine.Mathematiques; break;
        case "3": domaine = Domaine.Physique; break;
        default:
            client.Send(Encoding.ASCII.GetBytes("Domaine invalide.\n"));
            return;
    }

    client.Send(Encoding.ASCII.GetBytes("Mot de passe : "));
    string mdp = Receive(client);

    var membre = new Membre
    {
        Nom = nom,
        Prenom = prenom,
        Categorie = categorie,
        Matricule = matricule,
        Telephone = telephone,
        Courriel = courriel,
        DomaineActivite = domaine,
        ListeRouge = false,
        Admin = false,
        Mdp = mdp
    };

    services.AjouterMembre(membre);
    client.Send(Encoding.ASCII.GetBytes("Membre ajouté avec succès.\n"));
}

void SupprimerMembre(Socket client, Services services)
{
    client.Send(Encoding.ASCII.GetBytes("Entrez le nom du membre à supprimer : "));
    byte[] data = new byte[1024];
    int rec = client.Receive(data);
    string nom = Encoding.ASCII.GetString(data, 0, rec).Trim();

    if(services.RechercherMembreParNom(nom) != null)
    {
        //verifier si le membre existe avant de le supprimer
        if (services.SupprimerMembre(nom))
        {
            client.Send(Encoding.ASCII.GetBytes("Membre supprimé avec succès.\n"));
            return;
        }
    }
    client.Send(Encoding.ASCII.GetBytes("Impossible de supprimer le membre\n"));
}

void MettreSurListeRouge(Socket client, Services services)
{
    client.Send(Encoding.ASCII.GetBytes("Entrez le nom du membre  : "));
    byte[] data = new byte[1024];
    int rec = client.Receive(data);
    string nom = Encoding.ASCII.GetString(data, 0, rec).Trim();

    if (services.MettreSurLaListeRouge(nom))
    {
        client.Send(Encoding.ASCII.GetBytes($"Membre {nom} sur liste rouge.\n"));
    }
    else
    {
        client.Send(Encoding.ASCII.GetBytes("Aucun membre trouvé pour ce nom.\n"));

    }
    
}

void RetirerDeListeRouge(Socket client, Services services)
{
    client.Send(Encoding.ASCII.GetBytes("Entrez le nom du membre à retirer : "));
    byte[] data = new byte[1024];
    int rec = client.Receive(data);
    string nom = Encoding.ASCII.GetString(data, 0, rec).Trim();
    if (services.RetirerDeLaListeRouge(nom))
    {
        client.Send(Encoding.ASCII.GetBytes($"Membre {nom} retiré de la liste rouge.\n"));
    }
    else
    {
        client.Send(Encoding.ASCII.GetBytes("Aucun membre trouvé pour ce nom.\n"));

    }
}

void ListerProfesseursParDomaine(Socket client, Services services)
{
    // Envoi du sous-menu des domaines
    client.Send(Encoding.ASCII.GetBytes("Domaine (1=Informatique, 2=Mathematiques, 3=Physique) : "));

   // client.Send(Encoding.ASCII.GetBytes(sousMenu));

    // Réception du choix
    string choix = Receive(client);

    Domaine domaine;
    switch (choix)
    {
        case "1": domaine = Domaine.Informatique; break;
        case "2": domaine = Domaine.Mathematiques; break;
        case "3": domaine = Domaine.Physique; break;
        default:
            client.Send(Encoding.ASCII.GetBytes("Choix invalide.\n"));
            return;
    }

    // Recherche des professeurs dans le domaine
    var profs = services.RechercherProfesseursParDomaine(domaine);
    if (profs.Count == 0)
    {
        client.Send(Encoding.ASCII.GetBytes("Aucun professeur trouvé dans ce domaine.\n"));
    }
    else
    {
        foreach (var m in profs)
        {
            if (!m.ListeRouge)
            {
                client.Send(Encoding.ASCII.GetBytes(m.ToString() + "\n"));
            }
            else
            {
                string info = $"{m.Prenom} {m.Nom} (sur liste rouge)\n";
                client.Send(Encoding.ASCII.GetBytes(info));
            }
        }
    }
}

void ModifierMenbre(Socket client, Services services)
{
    client.Send(Encoding.ASCII.GetBytes("Nom du membre à modifier : "));
    string nomOriginal = Receive(client);

    var membre = services.RechercherMembreParNom(nomOriginal);
    if (membre == null)
    {
        client.Send(Encoding.ASCII.GetBytes("Membre introuvable.\n"));
        return;
    }

    client.Send(Encoding.ASCII.GetBytes("Nouveau prénom : "));
    string prenom = Receive(client);

    client.Send(Encoding.ASCII.GetBytes("Nouveau courriel : "));
    string courriel = Receive(client);

    membre.Prenom = prenom;
    membre.Courriel = courriel;

    services.ModifierMembre(nomOriginal, membre);
    client.Send(Encoding.ASCII.GetBytes("Membre modifié avec succès.\n"));
}

bool AuthentificationAdmin(Socket client, Services services)
{
    client.Send(Encoding.ASCII.GetBytes("Authentification administrateur\nEntrez votre nom administrateur : "));
    string nomAdmin = Receive(client);

    client.Send(Encoding.ASCII.GetBytes("Entrez votre mot de passe administrateur : "));
    string mdp = Receive(client);

    var utilisateurAdmin = services.RechercherMembreParNom(nomAdmin);
    if (utilisateurAdmin != null && utilisateurAdmin.Admin && utilisateurAdmin.Mdp.Equals(mdp))
    {
        client.Send(Encoding.ASCII.GetBytes("Connexion réussie\n"));
        return true;
    }

    client.Send(Encoding.ASCII.GetBytes("Connexion échouée\n"));
    return false;
}

//Vérifie si le client est sur la liste rouge
bool AuthentificationServeur(Socket client, Services services)
{
    client.Send(Encoding.ASCII.GetBytes("Connexion au serveur\nEntrez votre nom : "));
    string nom = Receive(client);

    client.Send(Encoding.ASCII.GetBytes("Entrez votre mot de passe : "));
    string courriel = Receive(client);

    var utilisateur = services.RechercherMembreParNom(nom);
    if (utilisateur != null && !utilisateur.ListeRouge && utilisateur.Mdp.Equals(courriel))
    {
        client.Send(Encoding.ASCII.GetBytes("Connexion réussie\n"));
        return true;
    }

    client.Send(Encoding.ASCII.GetBytes("Connexion échouée, vous n'avez pas accès au serveur : "));
    return false;
}

StartServer();
