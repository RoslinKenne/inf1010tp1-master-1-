namespace ServeurTP1;
using System.Security.Cryptography;
using System.Text.Json;

public class Services
{
    private readonly object gate = new();
    private readonly string path;
    private readonly List<Membre> membres;
    public Services(string? directory = null)
    {
        directory ??= Environment.GetEnvironmentVariable("PROJECT_DATA_DIR") ?? Path.Combine(AppContext.BaseDirectory,"data");
        Directory.CreateDirectory(directory);
        if(!OperatingSystem.IsWindows())File.SetUnixFileMode(directory,UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute);
        path=Path.Combine(directory,"membres.json");
        membres=File.Exists(path)?JsonSerializer.Deserialize<List<Membre>>(File.ReadAllText(path)) ?? new():new();
        var legacy=Environment.GetEnvironmentVariable("LEGACY_MEMBERS_FILE");
        if(!File.Exists(path) && legacy is not null && File.Exists(legacy)) {
            foreach(var line in File.ReadAllLines(legacy)) {
                var m=Membre.FromString(line);
                if(m is null || membres.Any(x=>x.Nom.Equals(m.Nom,StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidDataException("Fichier de migration invalide ou nom dupliqué");
                m.Mdp=Hash(m.Mdp);membres.Add(m);
            }
            if(membres.Count>0)Save();
        }
        if(membres.Count==0)
        {
            var password=Environment.GetEnvironmentVariable("ADMIN_PASSWORD");
            if(password is null || password.Length<12)throw new InvalidOperationException("Au premier lancement, définir ADMIN_PASSWORD (12 caractères minimum).");
            membres.Add(new Membre {Nom="admin",Prenom="Administrateur",Admin=true,Mdp=Hash(password)});
            Save();
        }
    }
    public static string Hash(string password)
    {
        var salt=RandomNumberGenerator.GetBytes(16);
        var hash=Rfc2898DeriveBytes.Pbkdf2(password,salt,210000,HashAlgorithmName.SHA256,32);
        return $"pbkdf2$210000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }
    private static bool Verify(string password,string hash)
    {
        try {
            var p=hash.Split('$');if(p.Length!=4 || p[0]!="pbkdf2" || p[1]!="210000")return false;
            var expected=Convert.FromBase64String(p[3]);
            var actual=Rfc2898DeriveBytes.Pbkdf2(password,Convert.FromBase64String(p[2]),210000,HashAlgorithmName.SHA256,32);
            return CryptographicOperations.FixedTimeEquals(expected,actual);
        } catch(FormatException){return false;}
    }
    private static Membre Copy(Membre m) => new() {Nom=m.Nom,Prenom=m.Prenom,Categorie=m.Categorie,Matricule=m.Matricule,Courriel=m.Courriel,Telephone=m.Telephone,DomaineActivite=m.DomaineActivite,ListeRouge=m.ListeRouge,Admin=m.Admin,Mdp=m.Mdp};
    private void Save()
    {
        string temporary=path+".tmp";
        File.WriteAllText(temporary,JsonSerializer.Serialize(membres));
        if(!OperatingSystem.IsWindows())File.SetUnixFileMode(temporary,UnixFileMode.UserRead|UnixFileMode.UserWrite);
        File.Move(temporary,path,true);
    }
    public Membre? Authentifier(string nom,string password) {lock(gate){var m=membres.FirstOrDefault(m=>m.Nom.Equals(nom,StringComparison.OrdinalIgnoreCase));return m!=null && !m.ListeRouge && Verify(password,m.Mdp)?Copy(m):null;}}
    public List<Membre> Tous() {lock(gate)return membres.Select(Copy).ToList();}
    public List<Membre> RechercherMembreParCategorie(Categorie cat) {lock(gate)return membres.Where(m=>m.Categorie==cat).Select(Copy).ToList();}
    public List<Membre> RechercherProfesseursParDomaine(Domaine d) {lock(gate)return membres.Where(m=>m.Categorie==Categorie.Professeur && m.DomaineActivite==d).Select(Copy).ToList();}
    public Membre? RechercherMembreParNom(string nom) {lock(gate){var m=membres.FirstOrDefault(m=>m.Nom.Equals(nom,StringComparison.OrdinalIgnoreCase));return m==null?null:Copy(m);}}
    public void AjouterMembre(Membre m)
    {
        if(string.IsNullOrWhiteSpace(m.Nom)||m.Nom.Length>100 || m.Prenom.Length>100 || m.Mdp.Length<12 || m.Mdp.Length>256 || !Enum.IsDefined(m.Categorie) || !Enum.IsDefined(m.DomaineActivite))throw new ArgumentException("Identité, catégorie, domaine ou mot de passe invalide.");
        lock(gate){if(membres.Any(x=>x.Nom.Equals(m.Nom,StringComparison.OrdinalIgnoreCase)))throw new ArgumentException("Nom déjà présent.");var copy=Copy(m);copy.Mdp=Hash(m.Mdp);copy.Admin=false;membres.Add(copy);Save();}
    }
    public bool SupprimerMembre(string nom) {lock(gate){var m=membres.FirstOrDefault(m=>m.Nom.Equals(nom,StringComparison.OrdinalIgnoreCase));if(m==null||m.Admin)return false;membres.Remove(m);Save();return true;}}
    public bool ModifierMembre(string nom,Membre nouveau) {lock(gate){var m=membres.FirstOrDefault(m=>m.Nom.Equals(nom,StringComparison.OrdinalIgnoreCase));if(m==null)return false;if(nouveau.Prenom.Length>100 || nouveau.Courriel.Length>254)throw new ArgumentException("Champ trop long.");m.Prenom=nouveau.Prenom;m.Courriel=nouveau.Courriel;Save();return true;}}
    public bool MettreSurLaListeRouge(string nom)=>SetRed(nom,true);
    public bool RetirerDeLaListeRouge(string nom)=>SetRed(nom,false);
    private bool SetRed(string nom,bool value){lock(gate){var m=membres.FirstOrDefault(m=>m.Nom.Equals(nom,StringComparison.OrdinalIgnoreCase));if(m==null||m.Admin)return false;m.ListeRouge=value;Save();return true;}}
}
