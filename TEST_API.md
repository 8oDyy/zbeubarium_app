# Test de l'API - Débogage

## ❌ Problème actuel

L'application reçoit du HTML au lieu de JSON, ce qui signifie que l'URL de l'API n'est pas correcte ou que l'API a une erreur.

## 🔍 Quelle est l'URL exacte de votre API ?

Testez ces URLs dans votre navigateur ou avec curl et dites-moi laquelle fonctionne :

### Option 1 : Sans /api
```bash
curl https://cielprojet.alwaysdata.net/getalllogin
```

### Option 2 : Avec /api
```bash
curl https://cielprojet.alwaysdata.net/api/getalllogin
```

### Option 3 : Avec un sous-dossier
```bash
curl https://cielprojet.alwaysdata.net/votre-dossier/getalllogin
```

### Option 4 : Fichier PHP
```bash
curl https://cielprojet.alwaysdata.net/getalllogin.php
```

## 📝 Quelle URL retourne du JSON ?

Une fois que vous avez trouvé l'URL qui fonctionne, donnez-moi :

1. **L'URL complète** qui retourne du JSON
2. **Un exemple de réponse** (les premières lignes suffisent)

Par exemple :
```
URL : https://cielprojet.alwaysdata.net/api/getalllogin.php
Réponse : [{"id_user":1,"username":"samy",...}]
```

## 🔧 Configuration actuelle

Dans `Services/AuthService.cs`, ligne 11 :
```csharp
private const string API_BASE_URL = "https://cielprojet.alwaysdata.net";
```

Ensuite l'app appelle :
- Login : `{API_BASE_URL}/getalllogin`
- Register : `{API_BASE_URL}/addlogin?username=X&email=Y&password=Z`

## 🧪 Test rapide

Pour tester rapidement, ouvrez votre navigateur et allez sur :
```
https://cielprojet.alwaysdata.net/getalllogin
```

**Que voyez-vous ?**
- ✅ Du JSON : `[{"id_user":1,...}]` → Bon !
- ❌ Une page HTML d'erreur → L'URL n'est pas bonne
- ❌ Page 404 → Le fichier n'existe pas à cet endroit

## 📂 Structure de votre serveur AlwaysData

Où avez-vous mis vos fichiers PHP ?
- `/www/getalllogin.php` ?
- `/www/api/getalllogin.php` ?
- `/www/public/getalllogin.php` ?
- Autre ?

## 🚀 Une fois l'URL trouvée

Dites-moi l'URL exacte et je mettrai à jour `AuthService.cs` avec la bonne configuration.
