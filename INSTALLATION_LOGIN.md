# Installation et Configuration du système de Login

## ✅ Fichiers créés

### Models
- ✅ `Models/User.cs` - Modèle utilisateur avec LoginRequest et LoginResponse

### Services
- ✅ `Services/AuthService.cs` - Service de communication avec l'API REST

### Controllers
- ✅ `Controller/AuthController.cs` - Logique d'authentification MVC

### Views
- ✅ `Views/LoginPage.xaml` - Interface de connexion moderne
- ✅ `Views/LoginPage.xaml.cs` - Code-behind de la page de login

### Configuration
- ✅ `App.xaml.cs` - Modifié pour démarrer sur LoginPage
- ✅ `MauiProgram.cs` - Injection de dépendances configurée
- ✅ `Models/AppState.cs` - Ajout de CurrentUser pour l'état global

## 🔧 Configuration requise

### 1. Modifier l'URL de votre API

Dans le fichier `/Services/AuthService.cs`, ligne 9 :

```csharp
private const string API_BASE_URL = "https://your-alwaysdata-api.com/api";
```

Remplacez par votre URL AlwaysData, par exemple :
```csharp
private const string API_BASE_URL = "https://votre-compte.alwaysdata.net/api";
```

### 2. Créer l'API REST sur AlwaysData

Utilisez le fichier `API_EXAMPLE.md` comme référence pour créer :
- `login.php` - Endpoint de connexion
- `validate.php` - Endpoint de validation de token
- `config.php` - Configuration de la base de données

### 3. Structure de la base de données

Votre table `Login` existe déjà avec :
- `IdUser` (INT, PRIMARY KEY, AUTO_INCREMENT)
- `username` (VARCHAR)
- `password` (VARCHAR) - **Important : doit être hashé avec bcrypt**
- `email` (VARCHAR)
- `creation_date` (DATETIME)

⚠️ **IMPORTANT** : Les mots de passe doivent être hashés côté serveur avec `password_hash()` en PHP.

## 🚀 Fonctionnement

### Au démarrage de l'application

1. **Vérification de session** : L'app vérifie si un token existe dans `SecureStorage`
2. **Si token valide** : Navigation automatique vers `AppShell` (page principale)
3. **Si pas de token** : Affichage de `LoginPage`

### Lors de la connexion

1. L'utilisateur entre username et password
2. `LoginPage` déclenche l'événement `LoginRequested`
3. `AuthController` reçoit l'événement et appelle `AuthService.LoginAsync()`
4. `AuthService` fait un POST vers votre API `/login`
5. Si succès :
   - Token stocké dans `SecureStorage`
   - User stocké dans `AppState.CurrentUser`
   - Navigation vers `AppShell`
6. Si échec : Message d'erreur affiché

### Stockage sécurisé

Les données suivantes sont stockées dans `SecureStorage` :
- `auth_token` : Token JWT
- `user_id` : ID de l'utilisateur
- `username` : Nom d'utilisateur
- `email` : Email de l'utilisateur

## 🧪 Test de l'application

### Sans API (test local)

Pour tester sans API, vous pouvez temporairement modifier `AuthService.LoginAsync()` :

```csharp
public async Task<LoginResponse> LoginAsync(string username, string password)
{
    // TEST MODE - À retirer en production
    if (username == "test" && password == "test")
    {
        return new LoginResponse
        {
            Success = true,
            Message = "Connexion réussie",
            User = new User
            {
                IdUser = 1,
                Username = "test",
                Email = "test@example.com",
                CreationDate = DateTime.Now
            },
            Token = "fake_token_for_testing"
        };
    }
    
    // Code API original...
}
```

### Avec API

1. Créez un utilisateur de test dans votre base de données
2. Lancez l'application
3. Entrez les identifiants de test
4. Vérifiez la connexion

## 🔐 Sécurité

### Implémenté
- ✅ Stockage sécurisé avec `SecureStorage`
- ✅ Communication HTTPS avec l'API
- ✅ Validation de token JWT
- ✅ Gestion des erreurs réseau

### À implémenter côté serveur
- ⚠️ Hash des mots de passe (bcrypt, argon2)
- ⚠️ Rate limiting sur l'API
- ⚠️ Protection CSRF
- ⚠️ Validation des entrées côté serveur

## 📱 Fonctionnalités futures

- [ ] Page d'inscription
- [ ] Récupération de mot de passe
- [ ] Bouton de déconnexion dans l'interface
- [ ] Rafraîchissement automatique du token
- [ ] Connexion avec réseaux sociaux

## 🐛 Débogage

### L'application ne démarre pas
- Vérifiez que tous les fichiers ont été créés
- Vérifiez les imports dans `App.xaml.cs` et `MauiProgram.cs`

### Erreur de connexion
- Vérifiez l'URL de l'API dans `AuthService.cs`
- Vérifiez que l'API est accessible (testez avec curl ou Postman)
- Vérifiez les logs de l'API côté serveur

### Token invalide
- Vérifiez que le endpoint `/validate` fonctionne
- Vérifiez que la clé secrète JWT est la même côté serveur

## 📞 Support

Pour toute question sur l'implémentation, vérifiez :
1. Le README.md principal
2. Le fichier API_EXAMPLE.md pour l'API
3. Les commentaires dans le code source
