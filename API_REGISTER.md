# API d'inscription - register.php

## Fichier à créer sur AlwaysData

Créez le fichier `/www/api/register.php` sur votre serveur AlwaysData avec le contenu suivant :

```php
<?php
require_once 'config.php';

// Gérer les requêtes OPTIONS (CORS preflight)
if ($_SERVER['REQUEST_METHOD'] === 'OPTIONS') {
    http_response_code(200);
    exit;
}

if ($_SERVER['REQUEST_METHOD'] !== 'POST') {
    http_response_code(405);
    echo json_encode(['success' => false, 'message' => 'Méthode non autorisée']);
    exit;
}

// Récupérer les données JSON
$input = json_decode(file_get_contents('php://input'), true);

if (!isset($input['username']) || !isset($input['email']) || !isset($input['password'])) {
    http_response_code(400);
    echo json_encode(['success' => false, 'message' => 'Données manquantes']);
    exit;
}

$username = trim($input['username']);
$email = trim($input['email']);
$password = $input['password'];

// Validation côté serveur
if (strlen($username) < 3 || strlen($username) > 50) {
    http_response_code(400);
    echo json_encode(['success' => false, 'message' => 'Le nom d\'utilisateur doit contenir entre 3 et 50 caractères']);
    exit;
}

if (!preg_match('/^[a-zA-Z0-9_]+$/', $username)) {
    http_response_code(400);
    echo json_encode(['success' => false, 'message' => 'Le nom d\'utilisateur ne peut contenir que des lettres, chiffres et _']);
    exit;
}

if (!filter_var($email, FILTER_VALIDATE_EMAIL)) {
    http_response_code(400);
    echo json_encode(['success' => false, 'message' => 'Email invalide']);
    exit;
}

if (strlen($password) < 6) {
    http_response_code(400);
    echo json_encode(['success' => false, 'message' => 'Le mot de passe doit contenir au moins 6 caractères']);
    exit;
}

try {
    $pdo = getDbConnection();
    
    // Vérifier si le nom d'utilisateur existe déjà
    $stmt = $pdo->prepare('SELECT IdUser FROM Login WHERE username = ?');
    $stmt->execute([$username]);
    if ($stmt->fetch()) {
        http_response_code(409); // Conflict
        echo json_encode(['success' => false, 'message' => 'Ce nom d\'utilisateur est déjà utilisé']);
        exit;
    }
    
    // Vérifier si l'email existe déjà
    $stmt = $pdo->prepare('SELECT IdUser FROM Login WHERE email = ?');
    $stmt->execute([$email]);
    if ($stmt->fetch()) {
        http_response_code(409); // Conflict
        echo json_encode(['success' => false, 'message' => 'Cet email est déjà utilisé']);
        exit;
    }
    
    // Hasher le mot de passe avec bcrypt
    $hashedPassword = password_hash($password, PASSWORD_BCRYPT);
    
    // Insérer le nouvel utilisateur
    $stmt = $pdo->prepare('INSERT INTO Login (username, email, password, creation_date) VALUES (?, ?, ?, NOW())');
    $stmt->execute([$username, $email, $hashedPassword]);
    
    // Récupérer l'ID du nouvel utilisateur
    $userId = $pdo->lastInsertId();
    
    // Récupérer les informations complètes de l'utilisateur
    $stmt = $pdo->prepare('SELECT IdUser, username, email, creation_date FROM Login WHERE IdUser = ?');
    $stmt->execute([$userId]);
    $user = $stmt->fetch(PDO::FETCH_ASSOC);
    
    // Retourner la réponse de succès
    http_response_code(201); // Created
    echo json_encode([
        'success' => true,
        'message' => 'Inscription réussie',
        'user' => [
            'idUser' => (int)$user['IdUser'],
            'username' => $user['username'],
            'email' => $user['email'],
            'creationDate' => $user['creation_date']
        ]
    ]);
    
} catch (PDOException $e) {
    http_response_code(500);
    echo json_encode(['success' => false, 'message' => 'Erreur serveur lors de l\'inscription']);
    // Log l'erreur pour le débogage (ne pas exposer les détails au client)
    error_log('Erreur inscription: ' . $e->getMessage());
}
?>
```

## Structure de la base de données

Votre table `Login` doit avoir cette structure :

```sql
CREATE TABLE IF NOT EXISTS Login (
    IdUser INT PRIMARY KEY AUTO_INCREMENT,
    username VARCHAR(50) UNIQUE NOT NULL,
    email VARCHAR(100) UNIQUE NOT NULL,
    password VARCHAR(255) NOT NULL,
    creation_date DATETIME DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_username (username),
    INDEX idx_email (email)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
```

### Points importants :

1. **UNIQUE sur username et email** : Empêche les doublons
2. **VARCHAR(255) pour password** : Nécessaire pour stocker le hash bcrypt
3. **INDEX** : Améliore les performances de recherche
4. **utf8mb4** : Support complet des caractères Unicode

## Vérification de la structure existante

Si votre table existe déjà, vérifiez qu'elle a les bonnes contraintes :

```sql
-- Vérifier la structure
DESCRIBE Login;

-- Ajouter UNIQUE sur username si manquant
ALTER TABLE Login ADD UNIQUE KEY unique_username (username);

-- Ajouter UNIQUE sur email si manquant
ALTER TABLE Login ADD UNIQUE KEY unique_email (email);

-- Modifier la taille du champ password si nécessaire
ALTER TABLE Login MODIFY password VARCHAR(255) NOT NULL;
```

## Migration des mots de passe existants

⚠️ **IMPORTANT** : Si vous avez déjà des utilisateurs avec des mots de passe non hashés :

```php
<?php
// migrate_passwords.php - À exécuter UNE SEULE FOIS
require_once 'config.php';

try {
    $pdo = getDbConnection();
    
    // Récupérer tous les utilisateurs
    $stmt = $pdo->query('SELECT IdUser, password FROM Login');
    $users = $stmt->fetchAll(PDO::FETCH_ASSOC);
    
    foreach ($users as $user) {
        // Vérifier si le mot de passe est déjà hashé (commence par $2y$ pour bcrypt)
        if (!str_starts_with($user['password'], '$2y$')) {
            // Hasher le mot de passe en clair
            $hashedPassword = password_hash($user['password'], PASSWORD_BCRYPT);
            
            // Mettre à jour
            $updateStmt = $pdo->prepare('UPDATE Login SET password = ? WHERE IdUser = ?');
            $updateStmt->execute([$hashedPassword, $user['IdUser']]);
            
            echo "Mot de passe hashé pour l'utilisateur ID: " . $user['IdUser'] . "\n";
        }
    }
    
    echo "Migration terminée avec succès!\n";
} catch (Exception $e) {
    echo "Erreur: " . $e->getMessage();
}
?>
```

## Test de l'API

### Avec curl :

```bash
# Test d'inscription
curl -X POST https://votre-domaine.alwaysdata.net/api/register.php \
  -H "Content-Type: application/json" \
  -d '{
    "username": "testuser",
    "email": "test@example.com",
    "password": "motdepasse123"
  }'
```

### Réponses attendues :

**Succès (201 Created) :**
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

**Username déjà utilisé (409 Conflict) :**
```json
{
  "success": false,
  "message": "Ce nom d'utilisateur est déjà utilisé"
}
```

**Email déjà utilisé (409 Conflict) :**
```json
{
  "success": false,
  "message": "Cet email est déjà utilisé"
}
```

**Validation échouée (400 Bad Request) :**
```json
{
  "success": false,
  "message": "Le mot de passe doit contenir au moins 6 caractères"
}
```

## Sécurité

✅ **Implémenté :**
- Hash bcrypt des mots de passe
- Validation des entrées côté serveur
- Vérification des doublons (username et email)
- Protection contre les injections SQL (requêtes préparées)
- Gestion appropriée des codes HTTP

⚠️ **À ajouter (recommandé) :**
- Rate limiting (limiter le nombre d'inscriptions par IP)
- CAPTCHA pour éviter les bots
- Validation d'email (envoi d'un lien de confirmation)
- Logs des tentatives d'inscription

## Checklist de déploiement

- [ ] Créer le fichier `register.php` dans `/www/api/`
- [ ] Vérifier que `config.php` existe et fonctionne
- [ ] Vérifier la structure de la table `Login`
- [ ] Ajouter les contraintes UNIQUE si manquantes
- [ ] Migrer les mots de passe existants si nécessaire
- [ ] Tester l'API avec curl ou Postman
- [ ] Mettre à jour l'URL dans `AuthService.cs`
- [ ] Tester depuis l'application mobile
