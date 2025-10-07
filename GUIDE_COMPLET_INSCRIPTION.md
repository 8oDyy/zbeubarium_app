# Guide complet : Configuration de l'inscription

## ✅ Ce qui a été créé dans l'application

### 1. Interface utilisateur
- **`Views/RegisterPage.xaml`** : Interface moderne d'inscription avec validation en temps réel
- **`Views/RegisterPage.xaml.cs`** : Logique de validation et interaction utilisateur

### 2. Logique métier
- **`Controller/AuthController.cs`** : Ajout de la méthode `Attach(RegisterPage)` et `Detach(RegisterPage)`
- **`Services/AuthService.cs`** : Méthode `RegisterAsync()` pour communiquer avec l'API

### 3. Modèles de données
- **`Models/User.cs`** : Ajout de `RegisterRequest` et `RegisterResponse`

### 4. Navigation
- **`App.xaml.cs`** : Utilisation de `NavigationPage` pour permettre la navigation
- **`Views/LoginPage.xaml.cs`** : Navigation vers RegisterPage via le lien "S'inscrire"

## 🔧 Configuration à faire sur AlwaysData

### Étape 1 : Vérifier/Modifier la structure de la base de données

Connectez-vous à votre base de données MySQL sur AlwaysData et exécutez :

```sql
-- Vérifier la structure actuelle
DESCRIBE Login;

-- Si la colonne password est trop courte (moins de 255 caractères)
ALTER TABLE Login MODIFY password VARCHAR(255) NOT NULL;

-- Ajouter les contraintes UNIQUE si elles n'existent pas
ALTER TABLE Login ADD UNIQUE KEY unique_username (username);
ALTER TABLE Login ADD UNIQUE KEY unique_email (email);

-- Ajouter des index pour améliorer les performances
CREATE INDEX idx_username ON Login(username);
CREATE INDEX idx_email ON Login(email);
```

### Étape 2 : Créer le fichier register.php

Sur votre serveur AlwaysData, créez le fichier `/www/api/register.php` :

**Chemin complet :** `/home/votre-compte/www/api/register.php`

Copiez le contenu du fichier `API_REGISTER.md` (section code PHP).

### Étape 3 : Vérifier que config.php existe

Assurez-vous que `/www/api/config.php` existe avec :
- Configuration de la connexion MySQL
- Fonction `getDbConnection()`
- Fonction `generateJWT()` (pour le login)
- Headers CORS configurés

Référez-vous au fichier `API_EXAMPLE.md` pour le contenu complet.

### Étape 4 : Migrer les mots de passe existants (SI NÉCESSAIRE)

⚠️ **IMPORTANT** : Si vous avez déjà des utilisateurs dans votre base avec des mots de passe en clair :

1. Créez un fichier temporaire `migrate_passwords.php` sur AlwaysData
2. Copiez le code de migration depuis `API_REGISTER.md`
3. Exécutez-le UNE SEULE FOIS via votre navigateur : `https://votre-domaine.alwaysdata.net/migrate_passwords.php`
4. **SUPPRIMEZ** le fichier après utilisation pour des raisons de sécurité

### Étape 5 : Configurer l'URL de l'API dans l'application

Dans `/Services/AuthService.cs`, ligne 11, remplacez :

```csharp
private const string API_BASE_URL = "https://your-alwaysdata-api.com/api";
```

Par votre URL réelle :

```csharp
private const string API_BASE_URL = "https://votre-compte.alwaysdata.net/api";
```

## 🧪 Tests à effectuer

### Test 1 : Tester l'API directement avec curl

```bash
# Test d'inscription
curl -X POST https://votre-domaine.alwaysdata.net/api/register.php \
  -H "Content-Type: application/json" \
  -d '{
    "username": "testuser",
    "email": "test@example.com",
    "password": "test123456"
  }'
```

**Résultat attendu :**
```json
{
  "success": true,
  "message": "Inscription réussie",
  "user": {
    "idUser": 1,
    "username": "testuser",
    "email": "test@example.com",
    "creationDate": "2025-10-06 11:30:00"
  }
}
```

### Test 2 : Tester depuis l'application

1. Lancez l'application
2. Sur la page de login, cliquez sur "S'inscrire"
3. Remplissez le formulaire :
   - Username : `testuser2`
   - Email : `test2@example.com`
   - Mot de passe : `test123456`
   - Confirmation : `test123456`
4. Cliquez sur "S'inscrire"
5. Vous devriez voir "Inscription réussie !" et être redirigé vers le login
6. Connectez-vous avec les nouveaux identifiants

### Test 3 : Vérifier les validations

Testez que ces cas sont bien gérés :

- ❌ Username trop court (< 3 caractères)
- ❌ Username avec caractères spéciaux
- ❌ Email invalide
- ❌ Mot de passe trop court (< 6 caractères)
- ❌ Mots de passe non identiques
- ❌ Username déjà existant
- ❌ Email déjà existant

## 📋 Checklist complète

### Côté serveur (AlwaysData)

- [ ] Base de données MySQL accessible
- [ ] Table `Login` avec la bonne structure
- [ ] Colonne `password` en VARCHAR(255)
- [ ] Contraintes UNIQUE sur `username` et `email`
- [ ] Fichier `/www/api/config.php` créé et configuré
- [ ] Fichier `/www/api/login.php` créé (pour le login)
- [ ] Fichier `/www/api/register.php` créé (pour l'inscription)
- [ ] Fichier `/www/api/validate.php` créé (pour la validation de token)
- [ ] Mots de passe existants migrés vers bcrypt (si applicable)
- [ ] Test API avec curl réussi

### Côté application mobile

- [ ] URL de l'API configurée dans `AuthService.cs`
- [ ] Application compile sans erreur
- [ ] Navigation Login → Register fonctionne
- [ ] Validation en temps réel fonctionne
- [ ] Inscription réussie redirige vers login
- [ ] Login avec nouveau compte fonctionne
- [ ] Messages d'erreur s'affichent correctement

## 🔐 Sécurité implémentée

### Côté client (Application)
✅ Validation des champs en temps réel
✅ Validation finale avant envoi
✅ Regex pour username (alphanumerique + underscore)
✅ Validation d'email avec `MailAddress`
✅ Vérification de la longueur du mot de passe
✅ Confirmation du mot de passe

### Côté serveur (API)
✅ Hash bcrypt des mots de passe
✅ Validation des entrées côté serveur
✅ Requêtes préparées (protection SQL injection)
✅ Vérification des doublons (username et email)
✅ Codes HTTP appropriés (201, 400, 409, 500)
✅ Headers CORS configurés

### Recommandations supplémentaires
⚠️ Rate limiting (limiter les tentatives)
⚠️ CAPTCHA pour éviter les bots
⚠️ Validation d'email par lien de confirmation
⚠️ Politique de mot de passe forte (majuscules, chiffres, symboles)
⚠️ Logs des tentatives d'inscription

## 🐛 Dépannage

### Erreur : "Erreur de connexion"
- Vérifiez que l'URL de l'API est correcte dans `AuthService.cs`
- Vérifiez que votre serveur AlwaysData est accessible
- Testez l'API avec curl depuis votre terminal

### Erreur : "Erreur serveur: 500"
- Consultez les logs PHP sur AlwaysData
- Vérifiez la connexion à la base de données dans `config.php`
- Vérifiez que la table `Login` existe

### Erreur : "Nom d'utilisateur déjà utilisé"
- C'est normal si vous essayez de créer un compte avec un username existant
- Essayez avec un autre username

### L'application ne compile pas
- Vérifiez que tous les fichiers ont été créés
- Nettoyez le projet : `dotnet clean`
- Restaurez les packages : `dotnet restore`
- Recompilez : `dotnet build`

### La navigation ne fonctionne pas
- Vérifiez que `App.xaml.cs` utilise bien `NavigationPage`
- Vérifiez que `LoginPage.xaml.cs` utilise `Navigation.PushAsync()`

## 📱 Fonctionnalités de la page d'inscription

### Validation en temps réel
- **Username** : 3-50 caractères, alphanumerique + underscore uniquement
- **Email** : Format email valide
- **Mot de passe** : Minimum 6 caractères
- **Confirmation** : Doit correspondre au mot de passe

### Messages d'erreur
- Affichage sous chaque champ en rouge
- Message général en cas d'erreur serveur
- Vibration légère en cas d'erreur (si supporté)

### Indicateur de chargement
- Spinner pendant l'appel API
- Désactivation des champs pendant le traitement

### Message de succès
- Affichage en vert
- Redirection automatique vers le login après 1.5 secondes

## 📞 Support

Pour toute question :
1. Consultez `API_REGISTER.md` pour les détails de l'API
2. Consultez `API_EXAMPLE.md` pour la configuration complète
3. Consultez `INSTALLATION_LOGIN.md` pour le système de login
4. Vérifiez les logs PHP sur AlwaysData
5. Testez l'API avec curl avant de tester depuis l'app

## 🎉 Prochaines étapes

Une fois l'inscription fonctionnelle, vous pouvez ajouter :
- [ ] Page de profil utilisateur
- [ ] Modification du mot de passe
- [ ] Récupération de mot de passe oublié
- [ ] Validation d'email par lien
- [ ] Connexion avec réseaux sociaux
- [ ] Photo de profil
- [ ] Paramètres utilisateur
