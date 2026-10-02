namespace ServeurTP1;

public class Membre
{
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public Categorie Categorie { get; set; }
    public string Matricule { get; set; } = "";
    public string Courriel { get; set; } = "";
    public string Telephone { get; set; } = "";
    public Domaine DomaineActivite  { get; set; }
    public bool ListeRouge { get; set; }
    public bool Admin { get; set; }
    public string Mdp { get; set; } = "";

    public override string ToString()
    {
        return $"{Nom},{Prenom},{Categorie},{Matricule},{Courriel},{Telephone},{DomaineActivite},{ListeRouge}";
    }

    public static Membre? FromString(string ligne)
    {
        var infos = ligne.Split(',');
        if (infos.Length != 10) return null;
        {
            
        }
        return new Membre
        {
            Nom = infos[0],
            Prenom = infos[1],
            Categorie = Enum.Parse<Categorie>(infos[2], true),
            Matricule = infos[3],
            Courriel = infos[4],
            Telephone = infos[5],
            DomaineActivite = Enum.Parse<Domaine>(infos[6], true),
            ListeRouge = bool.Parse(infos[7]),
            Admin = bool.Parse(infos[8]),
            Mdp = infos[9],
        };
    }
}