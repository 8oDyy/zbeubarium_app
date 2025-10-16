# Résumé : Configuration Login + Inscription

## 🎯 Ce qui a été fait

### Application mobile (.NET MAUI)

#### Fichiers créés
1. **Models/User.cs** - Modèles de données (User, LoginRequest, LoginResponse, RegisterRequest, RegisterResponse)
2. **Services/AuthService.cs** - Communication avec l'API REST
3. **Controller/AuthController.cs** - Logique métier MVC
4. **Views/LoginPage.xaml** + **LoginPage.xaml.cs** - Interface de connexion
5. **Views/RegisterPage.xaml** + **RegisterPage.xaml.cs** - Interface d'inscription

#### Fichiers modifiés
1. **Models/AppState.cs** - Ajout de `CurrentUser`
2. **App.xaml.cs** - Démarrage sur LoginPage avec vérification de session
3. **MauiProgram.cs** - Injection de dépendances
4. **zbeubarium_app.csproj** - Mise à jour version Microsoft.Maui.Controls

#### Documentation créée
1. **README.md** - Documentation générale
2. **INSTALLATION_LOGIN.md** - Guide d'installation du login
3. **API_EXAMPLE.md** - Exemples d'API PHP complets
4. **API_REGISTER.md** - Code PHP pour l'inscription
5. **GUIDE_COMPLET_INSCRIPTION.md** - Guide complet d'inscription
6. **RESUME_CONFIGURATION.md** - Ce fichier

## 📋 Ce que VOUS devez faire

### 1. Configuration de la base de données (5 minutes)

Connectez-vous à votre base MySQL sur AlwaysData et exécutez :

```sql
-- Modifier la taille du champ password
ALTER TABLE Login MODIFY password VARCHAR(255) NOT NULL;

-- Ajouter les contraintes UNIQUE
ALTER TABLE Login ADD UNIQUE KEY unique_username (username);
ALTER TABLE Login ADD UNIQUE KEY unique_email (email);

-- Ajouter des index
CREATE INDEX idx_username ON Login(username);
CREATE INDEX idx_email ON Login(email);
```

### 2. Créer les fichiers PHP sur AlwaysData (10 minutes)

Créez ces 3 fichiers dans `/www/api/` :

#### A. `/www/api/config.php`
Voir le contenu complet dans **API_EXAMPLE.md**

Points importants :
- Remplacez les informations de connexion MySQL
- Définissez une clé secrète JWT forte

#### B. `/www/api/login.php`
Voir le contenu complet dans **API_EXAMPLE.md**

#### C. `/www/api/register.php`
Voir le contenu complet dans **API_REGISTER.md**

### 3. Migrer les mots de passe existants (SI NÉCESSAIRE)

⚠️ **Seulement si vous avez déjà des utilisateurs avec des mots de passe en clair**

1. Créez `/www/migrate_passwords.php` (code dans API_REGISTER.md)
2. Exécutez via navigateur : `https://votre-domaine.alwaysdata.net/migrate_passwords.php`
3. **SUPPRIMEZ** le fichier après utilisation

### 4. Configurer l'URL de l'API dans l'application (1 minute)

Dans `/Services/AuthService.cs`, ligne 11 :

```csharp
private const string API_BASE_URL = "https://VOTRE-DOMAINE.alwaysdata.net/api";
```

Remplacez `VOTRE-DOMAINE` par votre vrai domaine AlwaysData.

### 5. Tester l'API avec curl (2 minutes)

```bash
# Test inscription
curl -X POST https://VOTRE-DOMAINE.alwaysdata.net/api/register.php \
  -H "Content-Type: application/json" \
  -d '{"username":"test","email":"test@test.com","password":"test123"}'

# Test login
curl -X POST https://VOTRE-DOMAINE.alwaysdata.net/api/login.php \
  -H "Content-Type: application/json" \
  -d '{"username":"test","password":"test123"}'
```

### 6. Compiler et tester l'application

```bash
cd /Users/boulicaut/zbeubarium_app
dotnet clean
dotnet restore
dotnet build
```

Puis lancez l'application et testez :
1. Inscription d'un nouvel utilisateur
2. Connexion avec ce compte
3. Vérification de la session (fermer et rouvrir l'app)

## 🔑 Informations importantes

### Structure de la table Login

```
IdUser          INT PRIMARY KEY AUTO_INCREMENT
username        VARCHAR(50) UNIQUE NOT NULL
email           VARCHAR(100) UNIQUE NOT NULL
password        VARCHAR(255) NOT NULL  ← Doit être 255 pour bcrypt
creation_date   DATETIME DEFAULT CURRENT_TIMESTAMP
```

### Endpoints API requis

| Endpoint | Méthode | Description |
|----------|---------|-------------|
| `/api/login.php` | POST | Connexion utilisateur |
| `/api/register.php` | POST | Inscription utilisateur |
| `/api/validate.php` | GET | Validation du token JWT |

### Format des requêtes

**Login :**
```json
{
  "username": "string",
  "password": "string"
}
```

**Register :**
```json
{
  "username": "string",
  "email": "string",
  "password": "string"
}
```

### Format des réponses

**Login réussi :**
```json
{
  "success": true,
  "message": "Connexion réussie",
  "user": {
    "idUser": 1,
    "username": "john",
    "email": "john@example.com",
    "creationDate": "2025-10-06 11:30:00"
  },
  "token": "jwt_token_here"
}
```

**Inscription réussie :**
```json
{
  "success": true,
  "message": "Inscription réussie",
  "user": {
    "idUser": 2,
    "username": "jane",
    "email": "jane@example.com",
    "creationDate": "2025-10-06 11:35:00"
  }
}
```

**Erreur :**
```json
{
  "success": false,
  "message": "Description de l'erreur"
}
```

## 🔐 Sécurité

### Implémenté ✅
- Hash bcrypt des mots de passe
- Stockage sécurisé avec SecureStorage
- Validation côté client et serveur
- Requêtes préparées (SQL injection)
- Contraintes UNIQUE en base
- Token JWT pour les sessions
- CORS configuré

### À ajouter (recommandé) ⚠️
- Rate limiting
- CAPTCHA
- Validation d'email par lien
- HTTPS obligatoire
- Logs de sécurité

## 📞 Aide et dépannage

### Problème : L'API ne répond pas
1. Vérifiez l'URL dans `AuthService.cs`
2. Testez avec curl
3. Vérifiez les logs PHP sur AlwaysData

### Problème : Erreur 500
1. Consultez les logs PHP
2. Vérifiez la connexion MySQL dans `config.php`
3. Vérifiez que la table `Login` existe

### Problème : "Username déjà utilisé"
- Normal si le username existe déjà
- Essayez avec un autre username

### Problème : L'app ne compile pas
```bash
dotnet clean
dotnet restore
dotnet build
```

## 📚 Documentation de référence

- **GUIDE_COMPLET_INSCRIPTION.md** - Guide détaillé étape par étape
- **API_REGISTER.md** - Code PHP complet pour l'inscription
- **API_EXAMPLE.md** - Tous les fichiers PHP nécessaires
- **INSTALLATION_LOGIN.md** - Configuration du système de login

## ✅ Checklist finale

### Base de données
- [ ] Champ `password` en VARCHAR(255)
- [ ] Contrainte UNIQUE sur `username`
- [ ] Contrainte UNIQUE sur `email`
- [ ] Index créés
- [ ] Mots de passe migrés vers bcrypt (si applicable)

### Serveur AlwaysData
- [ ] `/www/api/config.php` créé
- [ ] `/www/api/login.php` créé
- [ ] `/www/api/register.php` créé
- [ ] `/www/api/validate.php` créé
- [ ] Tests curl réussis

### Application mobile
- [ ] URL API configurée dans `AuthService.cs`
- [ ] Application compile
- [ ] Test inscription réussi
- [ ] Test login réussi
- [ ] Session persistante fonctionne

## 🎉 Résultat final

Une fois tout configuré, votre application aura :
- ✅ Page de login moderne
- ✅ Page d'inscription avec validation
- ✅ Authentification sécurisée via API REST
- ✅ Session persistante
- ✅ Navigation fluide
- ✅ Gestion des erreurs
- ✅ Architecture MVC propre
