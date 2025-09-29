# 🌱 Zbeubarium

## 📖 Présentation
Zbeubarium est un projet IoT et mobile visant à créer un terrarium connecté dédié à la culture de radis.  
Le système repose sur des capteurs reliés à un Raspberry Pi Pico, une API en PHP Slim, et une application mobile en .NET MAUI pour le suivi en temps réel.

## ⚙️ Fonctionnalités
- 🌡️ Mesure en temps réel : température, hygrométrie, humidité du sol  
- 📡 Communication via MQTT entre Pico et serveur  
- 🗄️ API Slim 4 + MySQL avec authentification JWT  
- 📱 Application mobile .NET MAUI affichant les données capteurs  
- 🧪 Suivi des expérimentations agricoles (radis)

## 📂 Architecture


Zbeubarium/
│── api/ # Backend PHP Slim
│── mobile/ # Application .NET MAUI (C#/XAML)
│── pico/ # Code MicroPython pour Raspberry Pi Pico
│── docs/ # Documentation technique
└── README.md # Ce fichier


## 🚀 Installation & Démarrage

### 🔌 Pico (capteurs)
1. Flasher le Raspberry Pi Pico avec MicroPython  
2. Copier `main.py`, `relay.py`, `mqtt_client.py`  
3. Configurer `secrets.py` avec identifiants Wi-Fi  
4. Vérifier la connexion MQTT  

### 🌐 API (backend)
1. Installer les dépendances : `composer install`  
2. Configurer `.env` avec infos MySQL + clé JWT  
3. Lancer le serveur : `php -S localhost:8080 -t public`  

### 📱 Application mobile
1. Ouvrir `mobile/` dans Visual Studio 2022  
2. Restaurer les dépendances NuGet  
3. Configurer l’URL API dans `AppConfig.cs`  
4. Lancer sur simulateur iOS/Android  

## 🔗 API Endpoints (exemples)
- `POST /login` → Authentification JWT  
- `GET /capteurs` → Liste des mesures  
- `POST /capteurs` → Ajouter une mesure  
- `GET /plantes` → Infos sur la culture  

## 📌 Roadmap
- [x] Mise en place des capteurs Pico  
- [x] API Slim 4 avec MySQL  
- [x] Application mobile de suivi  
- [ ] Ajout de graphiques temps réel  
- [ ] Contrôle automatique (ventilation, irrigation)  

## 👥 Contributeurs
- Tom Franzi  
- Alex (UI/UX Figma)  
- Matthyss (Discord bot & support)  

## 📜 Licence
Projet open-source dans le cadre du BTS CIEL.  
Licence MIT.
