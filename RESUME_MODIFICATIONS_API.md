# Résumé des modifications pour l'intégration API

## ✅ Modifications effectuées

### 1. `Services/AuthService.cs`

**URL de base configurée :**
```csharp
private const string API_BASE_URL = "https://cielprojet.alwaysdata.net";
```

**Méthode LoginAsync() :**
- Utilise `GET /getalllogin` pour récupérer tous les utilisateurs
- Compare le username et password avec la liste
- Retourne un LoginResponse avec succès ou échec

**Méthode RegisterAsync() :**
- Utilise `POST /addlogin?username=X&email=Y&password=Z`
- Envoie les paramètres dans l'URL (encodés)
- Retourne un RegisterResponse basé sur la réponse `{"success": true/false}`

**Méthode ValidateTokenAsync() :**
- Validation locale du token (pas de vérification serveur)

### 2. `Models/User.cs`

**Nouveaux modèles ajoutés :**

```csharp
// Modèle pour la réponse de /getalllogin
public class ApiUser
{
    [JsonPropertyName("id_user")]
    public int IdUser { get; set; }
    
    [JsonPropertyName("username")]
    public string Username { get; set; }
    
    [JsonPropertyName("password")]
    public string Password { get; set; }
    
    [JsonPropertyName("email")]
    public string Email { get; set; }
    
    [JsonPropertyName("date_creation")]
    public string DateCreation { get; set; }
}

// Modèle pour la réponse de /addlogin
public class ApiResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }
    
    [JsonPropertyName("error")]
    public string? Error { get; set; }
}
```

## 🔄 Flux de connexion

1. **Utilisateur entre username + password**
2. **App appelle** `GET https://cielprojet.alwaysdata.net/getalllogin`
3. **API retourne** la liste de tous les utilisateurs
4. **App compare** les credentials localement
5. **Si match** → Connexion réussie, création d'un token local
6. **Si pas de match** → Message "Identifiants incorrects"

## 🔄 Flux d'inscription

1. **Utilisateur remplit le formulaire** (username, email, password)
2. **App appelle** `POST https://cielprojet.alwaysdata.net/addlogin?username=X&email=Y&password=Z`
3. **API ajoute** l'utilisateur en base de données
4. **API retourne** `{"success": true}` ou `{"error": "message"}`
5. **Si success** → Redirection vers login
6. **Si error** → Affichage du message d'erreur

## 🧪 Comment tester

### Test manuel de l'API

```bash
# 1. Tester GET /getalllogin
curl https://cielprojet.alwaysdata.net/getalllogin

# Résultat attendu :
# [{"id_user":1,"username":"samy","password":"785","email":"samy@mail.com","date_creation":"2025-10-06 12:00:00"}]

# 2. Tester POST /addlogin
curl -X POST "https://cielprojet.alwaysdata.net/addlogin?username=testapp&email=test@app.com&password=test123"

# Résultat attendu :
# {"success":true}
```

### Test dans l'application

1. **Compilez l'application :**
   ```bash
   cd /Users/boulicaut/zbeubarium_app
   dotnet build
   ```

2. **Lancez l'application**

3. **Test inscription :**
   - Cliquez sur "S'inscrire"
   - Remplissez : username=`testuser`, email=`test@test.com`, password=`test123`
   - Cliquez sur "S'inscrire"
   - Vérifiez le message de succès

4. **Test connexion :**
   - Entrez : username=`samy`, password=`785` (ou un utilisateur existant)
   - Cliquez sur "Se connecter"
   - Vous devriez être redirigé vers l'app

## ⚠️ Points d'attention

### Sécurité
- ❌ Les mots de passe sont en clair dans votre API
- ❌ `/getalllogin` expose tous les mots de passe
- ⚠️ Pour une app en production, il faut absolument hasher les mots de passe

### Format des données
- ✅ L'app gère le mapping snake_case (API) → PascalCase (C#)
- ✅ Les attributs `[JsonPropertyName]` assurent la compatibilité

### Gestion des erreurs
- ✅ Messages d'erreur clairs affichés à l'utilisateur
- ✅ Gestion des erreurs réseau
- ✅ Timeout de 30 secondes sur les requêtes

## 📝 Fichiers modifiés

1. ✅ `Services/AuthService.cs` - Adaptation aux endpoints de votre API
2. ✅ `Models/User.cs` - Ajout des modèles ApiUser et ApiResponse
3. ✅ `INTEGRATION_API_ALWAYSDATA.md` - Documentation complète
4. ✅ `RESUME_MODIFICATIONS_API.md` - Ce fichier

## 🚀 Prochaines étapes

1. **Testez l'application** avec vos identifiants existants
2. **Vérifiez** que l'inscription fonctionne
3. **Vérifiez** que la connexion fonctionne

## 🐛 Si ça ne fonctionne pas

### Erreur "Erreur de connexion"
- Vérifiez que l'URL est accessible : `curl https://cielprojet.alwaysdata.net/getalllogin`
- Vérifiez votre connexion internet
- Vérifiez que l'API n'a pas de CORS bloquant

### Erreur "Identifiants incorrects"
- Vérifiez que le username existe dans `/getalllogin`
- Vérifiez que le password correspond exactement (sensible à la casse)
- Testez avec : username=`samy`, password=`785`

### Erreur lors de l'inscription
- Vérifiez que tous les champs sont remplis
- Vérifiez que le username n'existe pas déjà
- Testez manuellement avec curl

## 📞 Besoin d'aide ?

Si vous rencontrez des problèmes :
1. Consultez `INTEGRATION_API_ALWAYSDATA.md` pour plus de détails
2. Testez l'API manuellement avec curl
3. Vérifiez les messages d'erreur dans l'application
