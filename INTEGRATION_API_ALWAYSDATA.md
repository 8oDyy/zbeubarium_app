# Intégration avec l'API AlwaysData

## ✅ Configuration effectuée

L'application a été adaptée pour fonctionner avec votre API existante sur `https://cielprojet.alwaysdata.net`.

## Endpoints utilisés

### 1. Login (Connexion)
**Endpoint API :** `GET /getalllogin`

**Fonctionnement :**
- L'application récupère tous les utilisateurs
- Compare le username et password fournis avec la liste
- Si correspondance trouvée → connexion réussie
- Sinon → identifiants incorrects

**Exemple de réponse API :**
```json
[
  {
    "id_user": 1,
    "username": "samy",
    "password": "785",
    "email": "samy@mail.com",
    "date_creation": "2025-10-06 12:00:00"
  }
]
```

### 2. Register (Inscription)
**Endpoint API :** `POST /addlogin?username=XXX&email=XXX&password=XXX`

**Fonctionnement :**
- L'application envoie les données en paramètres d'URL
- L'API ajoute l'utilisateur dans la base de données
- Retourne `{"success": true}` si réussi

**Exemple de réponse API :**
```json
{
  "success": true
}
```

**En cas d'erreur :**
```json
{
  "error": "username, password et email requis"
}
```

## Modifications apportées

### 1. `Services/AuthService.cs`
- ✅ URL de base : `https://cielprojet.alwaysdata.net`
- ✅ Méthode `LoginAsync()` : Utilise `GET /getalllogin` et compare les credentials
- ✅ Méthode `RegisterAsync()` : Utilise `POST /addlogin` avec paramètres d'URL
- ✅ Méthode `ValidateTokenAsync()` : Validation locale du token

### 2. `Models/User.cs`
- ✅ Ajout de `ApiUser` : Modèle correspondant à votre API
- ✅ Ajout de `ApiResponse` : Pour gérer les réponses success/error
- ✅ Attributs `[JsonPropertyName]` : Pour mapper les noms de champs (snake_case → PascalCase)

## ⚠️ Sécurité

**IMPORTANT :** Votre API actuelle stocke les mots de passe en clair et les retourne dans `/getalllogin`. 

### Problèmes de sécurité :
1. ❌ Mots de passe en clair dans la base de données
2. ❌ Mots de passe exposés dans l'API GET
3. ❌ Pas de hashage (bcrypt, argon2)
4. ❌ Pas d'authentification JWT

### Recommandations :
Pour une application en production, vous devriez :
1. **Hasher les mots de passe** avec bcrypt ou argon2
2. **Créer un endpoint `/login`** dédié qui :
   - Accepte username + password
   - Compare avec le hash en base
   - Retourne un token JWT
   - Ne retourne JAMAIS le mot de passe
3. **Ne pas exposer les mots de passe** dans `/getalllogin`

## Test de l'application

### 1. Tester l'inscription
1. Lancez l'application
2. Cliquez sur "S'inscrire"
3. Remplissez le formulaire :
   - Username : `testuser`
   - Email : `test@example.com`
   - Mot de passe : `test123`
4. Cliquez sur "S'inscrire"
5. Vérifiez dans votre base de données que l'utilisateur a été créé

### 2. Tester la connexion
1. Sur la page de login
2. Entrez les identifiants :
   - Username : `samy` (ou un utilisateur existant)
   - Mot de passe : `785` (le mot de passe correspondant)
3. Cliquez sur "Se connecter"
4. Vous devriez être redirigé vers l'application

## Débogage

### Si la connexion ne fonctionne pas :

1. **Vérifiez l'URL de l'API**
   - Ouvrez `Services/AuthService.cs`
   - Ligne 11 : `private const string API_BASE_URL = "https://cielprojet.alwaysdata.net";`
   - Assurez-vous que c'est la bonne URL

2. **Testez l'API manuellement**
   ```bash
   # Test GET /getalllogin
   curl https://cielprojet.alwaysdata.net/getalllogin
   
   # Test POST /addlogin
   curl -X POST "https://cielprojet.alwaysdata.net/addlogin?username=test&email=test@test.com&password=test123"
   ```

3. **Vérifiez les logs**
   - Les messages d'erreur s'affichent dans l'application
   - Format : "Erreur de connexion: [détails]"

### Si l'inscription ne fonctionne pas :

1. **Vérifiez que l'endpoint accepte les paramètres d'URL**
   - L'application envoie : `POST /addlogin?username=X&email=Y&password=Z`
   - Votre API doit accepter ce format

2. **Vérifiez les contraintes de la base de données**
   - Username unique ?
   - Email unique ?
   - Longueur maximale des champs ?

## Structure de données

### Mapping des champs

| API (snake_case) | Application (PascalCase) |
|------------------|--------------------------|
| `id_user`        | `IdUser`                 |
| `username`       | `Username`               |
| `password`       | `Password`               |
| `email`          | `Email`                  |
| `date_creation`  | `DateCreation`           |

## Prochaines étapes

Pour améliorer l'application :

1. **Sécurité**
   - [ ] Implémenter le hashage des mots de passe côté serveur
   - [ ] Créer un endpoint `/login` dédié
   - [ ] Implémenter JWT pour les tokens
   - [ ] Ne plus exposer les mots de passe dans `/getalllogin`

2. **Fonctionnalités**
   - [ ] Récupération de mot de passe oublié
   - [ ] Modification du profil utilisateur (utiliser `/modifierlogin`)
   - [ ] Suppression de compte (utiliser `/deletelogin`)
   - [ ] Validation d'email

3. **Performance**
   - [ ] Mettre en cache la liste des utilisateurs
   - [ ] Pagination pour `/getalllogin`

## Support

Si vous rencontrez des problèmes :
1. Vérifiez que l'API est accessible : `curl https://cielprojet.alwaysdata.net/getalllogin`
2. Vérifiez les logs de l'application
3. Testez les endpoints manuellement avec curl ou Postman
