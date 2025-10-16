# Exemple d'API REST pour AlwaysData

## Structure des fichiers sur AlwaysData

```
/www/
  /api/
    login.php
    validate.php
    config.php
```

## config.php

```php
<?php
header('Content-Type: application/json');
header('Access-Control-Allow-Origin: *');
header('Access-Control-Allow-Methods: GET, POST, OPTIONS');
header('Access-Control-Allow-Headers: Content-Type, Authorization');

// Configuration de la base de données
define('DB_HOST', 'mysql-votre-compte.alwaysdata.net');
define('DB_NAME', 'votre-compte_zbeubarium');
define('DB_USER', 'votre-compte');
define('DB_PASS', 'votre-mot-de-passe');

// Clé secrète pour JWT
define('JWT_SECRET', 'votre-cle-secrete-tres-longue-et-aleatoire');

function getDbConnection() {
    try {
        $pdo = new PDO(
            "mysql:host=" . DB_HOST . ";dbname=" . DB_NAME . ";charset=utf8mb4",
            DB_USER,
            DB_PASS,
            [PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION]
        );
        return $pdo;
    } catch (PDOException $e) {
        http_response_code(500);
        echo json_encode(['success' => false, 'message' => 'Erreur de connexion à la base de données']);
        exit;
    }
}

function generateJWT($userId, $username) {
    $header = json_encode(['typ' => 'JWT', 'alg' => 'HS256']);
    $payload = json_encode([
        'userId' => $userId,
        'username' => $username,
        'exp' => time() + (7 * 24 * 60 * 60) // 7 jours
    ]);
    
    $base64UrlHeader = str_replace(['+', '/', '='], ['-', '_', ''], base64_encode($header));
    $base64UrlPayload = str_replace(['+', '/', '='], ['-', '_', ''], base64_encode($payload));
    
    $signature = hash_hmac('sha256', $base64UrlHeader . "." . $base64UrlPayload, JWT_SECRET, true);
    $base64UrlSignature = str_replace(['+', '/', '='], ['-', '_', ''], base64_encode($signature));
    
    return $base64UrlHeader . "." . $base64UrlPayload . "." . $base64UrlSignature;
}

function validateJWT($token) {
    $parts = explode('.', $token);
    if (count($parts) !== 3) return false;
    
    list($header, $payload, $signature) = $parts;
    
    $validSignature = hash_hmac('sha256', $header . "." . $payload, JWT_SECRET, true);
    $validBase64Signature = str_replace(['+', '/', '='], ['-', '_', ''], base64_encode($validSignature));
    
    if ($signature !== $validBase64Signature) return false;
    
    $payloadData = json_decode(base64_decode(str_replace(['-', '_'], ['+', '/'], $payload)), true);
    
    if ($payloadData['exp'] < time()) return false;
    
    return $payloadData;
}
?>
```

## login.php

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

if (!isset($input['username']) || !isset($input['password'])) {
    http_response_code(400);
    echo json_encode(['success' => false, 'message' => 'Données manquantes']);
    exit;
}

$username = trim($input['username']);
$password = $input['password'];

try {
    $pdo = getDbConnection();
    
    // Récupérer l'utilisateur
    $stmt = $pdo->prepare('SELECT IdUser, username, password, email, creation_date FROM Login WHERE username = ?');
    $stmt->execute([$username]);
    $user = $stmt->fetch(PDO::FETCH_ASSOC);
    
    if (!$user) {
        http_response_code(401);
        echo json_encode(['success' => false, 'message' => 'Identifiants incorrects']);
        exit;
    }
    
    // Vérifier le mot de passe
    // IMPORTANT: Utilisez password_hash() lors de l'inscription et password_verify() ici
    if (!password_verify($password, $user['password'])) {
        http_response_code(401);
        echo json_encode(['success' => false, 'message' => 'Identifiants incorrects']);
        exit;
    }
    
    // Générer le token JWT
    $token = generateJWT($user['IdUser'], $user['username']);
    
    // Retourner la réponse (sans le mot de passe)
    unset($user['password']);
    
    echo json_encode([
        'success' => true,
        'message' => 'Connexion réussie',
        'user' => [
            'idUser' => (int)$user['IdUser'],
            'username' => $user['username'],
            'email' => $user['email'],
            'creationDate' => $user['creation_date']
        ],
        'token' => $token
    ]);
    
} catch (Exception $e) {
    http_response_code(500);
    echo json_encode(['success' => false, 'message' => 'Erreur serveur']);
}
?>
```

## validate.php

```php
<?php
require_once 'config.php';

if ($_SERVER['REQUEST_METHOD'] === 'OPTIONS') {
    http_response_code(200);
    exit;
}

if ($_SERVER['REQUEST_METHOD'] !== 'GET') {
    http_response_code(405);
    echo json_encode(['success' => false, 'message' => 'Méthode non autorisée']);
    exit;
}

// Récupérer le token depuis l'en-tête Authorization
$headers = getallheaders();
$authHeader = isset($headers['Authorization']) ? $headers['Authorization'] : '';

if (empty($authHeader) || !preg_match('/Bearer\s+(.*)$/i', $authHeader, $matches)) {
    http_response_code(401);
    echo json_encode(['success' => false, 'message' => 'Token manquant']);
    exit;
}

$token = $matches[1];
$payload = validateJWT($token);

if (!$payload) {
    http_response_code(401);
    echo json_encode(['success' => false, 'message' => 'Token invalide ou expiré']);
    exit;
}

// Token valide
http_response_code(200);
echo json_encode([
    'success' => true,
    'message' => 'Token valide',
    'userId' => $payload['userId'],
    'username' => $payload['username']
]);
?>
```

## Création d'un utilisateur de test

```php
<?php
// create_test_user.php - À exécuter une seule fois pour créer un utilisateur de test
require_once 'config.php';

$username = 'test';
$password = 'test123';
$email = 'test@example.com';

$hashedPassword = password_hash($password, PASSWORD_BCRYPT);

try {
    $pdo = getDbConnection();
    $stmt = $pdo->prepare('INSERT INTO Login (username, password, email) VALUES (?, ?, ?)');
    $stmt->execute([$username, $hashedPassword, $email]);
    
    echo "Utilisateur de test créé avec succès!\n";
    echo "Username: $username\n";
    echo "Password: $password\n";
} catch (Exception $e) {
    echo "Erreur: " . $e->getMessage();
}
?>
```

## Test avec curl

```bash
# Test login
curl -X POST https://votre-domaine.alwaysdata.net/api/login.php \
  -H "Content-Type: application/json" \
  -d '{"username":"test","password":"test123"}'

# Test validation (remplacez YOUR_TOKEN par le token reçu)
curl -X GET https://votre-domaine.alwaysdata.net/api/validate.php \
  -H "Authorization: Bearer YOUR_TOKEN"
```
