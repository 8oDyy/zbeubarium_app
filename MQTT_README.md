# Guide d'utilisation MQTT

## 📋 Vue d'ensemble

L'application intègre maintenant un client MQTT complet permettant de :
- Se connecter à un broker MQTT
- S'abonner à des topics
- Publier des messages
- Recevoir des messages en temps réel

## 🚀 Démarrage rapide

### 1. Accéder à la page MQTT
- Lancez l'application
- Cliquez sur l'onglet **MQTT** dans la barre de navigation

### 2. Se connecter à un broker

**Broker de test public (recommandé pour les tests) :**
- **Broker** : `broker.hivemq.com`
- **Port** : `1883`
- Username et Password : laisser vide

**Autres brokers publics :**
- `test.mosquitto.org` (port 1883)
- `broker.emqx.io` (port 1883)

### 3. S'abonner à un topic
1. Entrez un nom de topic (ex: `test/topic` ou `maison/temperature`)
2. Cliquez sur **S'abonner**
3. Les messages reçus apparaîtront dans la zone "Messages reçus"

### 4. Publier un message
1. Entrez le topic de destination
2. Entrez votre message
3. Cliquez sur **Publier**

## 🔧 Fonctionnalités

### Service MqttService
Le service `MqttService` offre les méthodes suivantes :
- `ConnectAsync()` - Connexion au broker
- `DisconnectAsync()` - Déconnexion
- `SubscribeAsync()` - Abonnement à un topic
- `UnsubscribeAsync()` - Désabonnement
- `PublishAsync()` - Publication d'un message

### Événements
- `MessageReceived` - Déclenché à la réception d'un message
- `StatusChanged` - Déclenché lors d'un changement de statut

## 📦 Package utilisé

- **MQTTnet** v4.3.3.952 - Client MQTT moderne et performant pour .NET

## 💡 Exemples d'utilisation

### Test simple
1. Connectez-vous à `broker.hivemq.com:1883`
2. Abonnez-vous au topic `test/maui`
3. Publiez un message sur `test/maui`
4. Vous devriez voir votre message dans la zone de réception

### Test avec plusieurs appareils
1. Lancez l'app sur plusieurs appareils
2. Connectez-les tous au même broker
3. Abonnez-les au même topic (ex: `chat/general`)
4. Publiez des messages depuis n'importe quel appareil
5. Tous les appareils recevront les messages

## 🔐 Sécurité

Pour un usage en production :
- Utilisez un broker privé avec authentification
- Configurez TLS/SSL (port 8883)
- Utilisez des credentials sécurisés
- Ne partagez jamais vos identifiants dans le code

## 🛠️ Architecture

```
Services/
  └── MqttService.cs          # Service MQTT singleton

Views/
  ├── MqttTestPage.xaml       # Interface utilisateur
  └── MqttTestPage.xaml.cs    # Logique de la page

MauiProgram.cs                # Enregistrement des services
AppShell.xaml                 # Navigation
```

## 📝 Notes

- Le service MQTT est enregistré en tant que Singleton
- Les événements sont automatiquement gérés sur le thread UI
- La qualité de service (QoS) par défaut est "AtLeastOnce"
- Les messages ne sont pas persistants (retain = false)
