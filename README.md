# zbeubarium_app

Application mobile .NET MAUI pour la gestion d'un terrarium avec architecture MVC.

## Architecture

- **Models** : Entités de données (`User`, `AppState`)
- **Views** : Pages XAML (LoginPage, AccueilPage, CulturePage, ActionsPage)
- **Controllers** : Logique métier (AuthController, CultureController)
- **Services** : Communication API (AuthService, CultureService)

## Configuration de l'authentification

### 1. Configuration de l'API REST

Modifiez l'URL de votre API dans `/Services/AuthService.cs` :

```csharp
private const string API_BASE_URL = "https://votre-domaine.alwaysdata.net/api";
```

### 2. Structure de l'API attendue

L'application s'attend à ces endpoints :

#### POST `/api/login`
**Request:**
```json
{
  "username": "string",
  "password": "string"
}
```

**Response (succès):**
```json
{
  "success": true,
  "message": "Connexion réussie",
  "user": {
    "idUser": 1,
    "username": "john_doe",
    "email": "john@example.com",
    "creationDate": "2025-01-01T00:00:00Z"
  },
  "token": "jwt_token_here"
}
```

**Response (échec):**
```json
{
  "success": false,
  "message": "Identifiants incorrects"
}
```

#### GET `/api/validate`
**Headers:**
```
Authorization: Bearer {token}
```

**Response:**
- 200 OK si le token est valide
- 401 Unauthorized si le token est invalide

### 3. Structure de la base de données

Table `Login` sur AlwaysData (MySQL) :

```sql
CREATE TABLE Login (
    IdUser INT PRIMARY KEY AUTO_INCREMENT,
    username VARCHAR(50) UNIQUE NOT NULL,
    password VARCHAR(255) NOT NULL,  -- Hash bcrypt recommandé
    email VARCHAR(100) UNIQUE NOT NULL,
    creation_date DATETIME DEFAULT CURRENT_TIMESTAMP
);
```

### 4. Sécurité

- Les mots de passe doivent être hashés côté serveur (bcrypt, argon2)
- Le token JWT est stocké de manière sécurisée via `SecureStorage`
- Les données utilisateur sont persistées localement après connexion

## Fonctionnalités d'authentification

- ✅ Page de login au démarrage
- ✅ Validation des champs
- ✅ Stockage sécurisé des credentials
- ✅ Vérification de session au démarrage
- ✅ Navigation automatique vers l'app si session valide
- ✅ Gestion des erreurs réseau
- 🔄 Page d'inscription (à implémenter)

## Utilisation

1. Au premier lancement, l'utilisateur voit la page de login
2. Après connexion réussie, redirection vers l'application principale (AppShell)
3. Aux lancements suivants, si le token est valide, l'utilisateur est connecté automatiquement
4. Pour se déconnecter, appeler `AuthController.LogoutAsync()`