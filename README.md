# Gestion de membres : client/serveur C# avec TLS

Prérequis : SDK .NET 8 et Python 3 pour les tests. Le serveur écoute uniquement sur localhost.

```sh
dotnet build inf1010tp1-master/ServeurTP1/ServeurTP1.csproj
dotnet build inf1010tp1-master/ClientTP1/ClientTP1.csproj
```

Premier lancement, depuis un terminal : définir `ADMIN_PASSWORD` avec un mot de passe local d’au moins 12 caractères, puis :

```sh
dotnet run --project inf1010tp1-master/ServeurTP1/ServeurTP1.csproj
```

Dans un second terminal, utiliser le chemin du certificat **public** affiché par le serveur :

```sh
dotnet run --project inf1010tp1-master/ClientTP1/ClientTP1.csproj -- chemin/server-certificate.pem
```

Connexion initiale : nom `admin` et mot de passe configuré. La saisie du mot de passe est masquée dans un terminal interactif. Pour créer un membre, choisir 4 et fournir par exemple :

```json
{"Nom":"nouveau","Prenom":"Prénom","Categorie":0,"DomaineActivite":0,"Mdp":"choisir-un-mot-de-passe-local","Courriel":"nom@example.test"}
```

Catégories : 0 étudiant, 1 professeur, 2 auxiliaire. Domaines : 0 informatique, 1 mathématiques, 2 physique. Pour modifier un membre (6), fournir Nom, Prenom et Courriel ; le mot de passe et les droits existants sont conservés. Seul l’administrateur peut ajouter, modifier, supprimer, bloquer ou débloquer. Le compte administrateur ne peut pas être supprimé ni bloqué.

Les échanges JSON sont délimités par une fin de ligne en UTF-8 sur TLS. Le client vérifie le certificat public fourni explicitement. Les mots de passe sont hachés avec PBKDF2-SHA256 (210 000 itérations et sel aléatoire), jamais renvoyés dans les réponses. La persistance JSON est atomique et synchronisée. Les données et la clé privée locale du certificat sont exclues de Git. Le certificat de développement est valide un an ; le remplacer après expiration.

Variables facultatives : `PROJECT_DATA_DIR` pour les données/certificats, `SERVER_PORT` (11000 par défaut), et `LEGACY_MEMBERS_FILE` pour migrer un ancien membres.txt vers des mots de passe hachés au premier démarrage. Sauvegarder l’ancien fichier avant migration, vérifier le résultat puis retirer le fichier en clair. Les anciens mots de passe déjà publiés doivent être remplacés. Le fichier d’exemple en clair n’est plus distribué.

```sh
python3 tests/test_tls.py
```

Tests : client console réel, authentification, Unicode, fragmentation et regroupement TCP, CRUD, droits d’accès, blocage, accès simultanés, hachage et persistance après redémarrage. Les fixtures sont temporaires et ne sont pas des comptes réels.

## Validation

Les tests couvrent les scénarios décrits ci-dessous. Ils vérifient la version corrigée ; ils ne garantissent pas tous les usages possibles.
