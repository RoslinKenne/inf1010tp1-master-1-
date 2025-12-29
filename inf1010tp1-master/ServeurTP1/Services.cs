namespace ServeurTP1;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// Classe centralisant la logique métier et la persistance des membres
public class Services
{
    private const string FichierMembres = "membres.txt"; // Fichier de stockage
    private List<Membre> membres = new List<Membre>();   // Liste en mémoire

    public Services()
    {
        ChargerDepuisFichier(); // Chargement initial
    }

    //  Charge les membres depuis le fichier texte
    private void ChargerDepuisFichier()
    {
        if (!File.Exists(FichierMembres)) return;

        foreach (var ligne in File.ReadAllLines(FichierMembres))
        {
            try
            {
                var m = Membre.FromString(ligne);
                if (m != null) membres.Add(m);
            }
            catch
            {
                // Ignore les lignes corrompues
            }
        }
    }

    //  Sauvegarde tous les membres dans le fichier
    private void SauvegarderDansFichier()
    {
        var lignes = membres.Select(m => m.ToString() + "," + m.Admin + "," + m.Mdp).ToArray();
        File.WriteAllLines(FichierMembres, lignes);
    }

    //  Recherche par catégorie
    public List<Membre> RechercherMembreParCategorie(Categorie cat) =>
        membres.Where(m => m.Categorie == cat).ToList();

    // Recherche des professeurs par domaine
    public List<Membre> RechercherProfesseursParDomaine(Domaine domaine) =>
        membres.Where(m => m.Categorie == Categorie.Professeur && m.DomaineActivite == domaine).ToList();

    // Recherche par nom
    public Membre RechercherMembreParNom(string nom) =>
        membres.FirstOrDefault(m => m.Nom.Equals(nom, StringComparison.OrdinalIgnoreCase));

    // Ajout d’un membre
    public void AjouterMembre(Membre membre)
    {
        membres.Add(membre);
        SauvegarderDansFichier();
    }
    public bool ModifierMembre(string nomOriginal, Membre nouveau)
    {
        // Recherche du membre à modifier
        var membreExistant = RechercherMembreParNom(nomOriginal);
        if (membreExistant == null)
            return false; // Aucun membre trouvé

        // Mise à jour des champs
        membreExistant.Nom = nouveau.Nom;
        membreExistant.Prenom = nouveau.Prenom;
        membreExistant.Categorie = nouveau.Categorie;
        membreExistant.Matricule = nouveau.Matricule;
        membreExistant.Courriel = nouveau.Courriel;
        membreExistant.Telephone = nouveau.Telephone;
        membreExistant.DomaineActivite = nouveau.DomaineActivite;
        membreExistant.ListeRouge = nouveau.ListeRouge;
        membreExistant.Admin = nouveau.Admin;
        membreExistant.Mdp = nouveau.Mdp;

        // Sauvegarde dans le fichier
        SauvegarderDansFichier();
        return true;
    }

    // Suppression d’un membre
    public bool SupprimerMembre(string nom)
    {
        var m = RechercherMembreParNom(nom);
        if (m == null) return false;
        membres.Remove(m);
        SauvegarderDansFichier();
        return true;
    }

    //  Mise sur liste rouge
    public bool MettreSurLaListeRouge(string nom)
    {
        var m = RechercherMembreParNom(nom);
        if (m == null) return false;
        m.ListeRouge = true;
        SauvegarderDansFichier();
        return true;
    }

    // Retrait de la liste rouge
    public bool RetirerDeLaListeRouge(string nom)
    {
        var m = RechercherMembreParNom(nom);
        if (m == null) return false;
        m.ListeRouge = false;
        SauvegarderDansFichier();
        return true;
    }
}