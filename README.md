# OnionArchitecture : ASP.NET Core 10 + Keycloak + Serilog + Kafka + Angular

API Produits / Catégories en Onion Architecture (Domain, Application, Infrastructure, WebApi),
sécurisée par **Keycloak** (JWT), journalisée avec **Serilog** vers la console, un fichier et **Seq**,
avec un client **Angular** connecté à Keycloak (Authorization Code + PKCE).
Chaque création, modification ou suppression de produit publie un événement sur **Kafka**, relu par un consommateur qui écrit une ligne d'audit.

## Prérequis
- .NET 10 SDK, Docker Desktop, Node.js 22.22.3+ (ou 24.15+)

## Démarrage
```powershell
docker compose up -d                                   # PostgreSQL, Keycloak, Seq, Kafka
dotnet run --project src/WebApi/WebApi.csproj          # API : http://localhost:5031
cd src/Client/onion-client; npm install; npm start     # Angular : http://localhost:4200
```
Créer le topic Kafka (3 partitions), une seule fois après chaque `docker compose down` :
```powershell
docker exec onion-kafka /opt/kafka/bin/kafka-topics.sh --bootstrap-server localhost:9092 --create --if-not-exists --topic product-events --partitions 3 --replication-factor 1
```
Keycloak met environ une minute à importer le realm `onion` au premier démarrage.
Les migrations EF Core s'appliquent automatiquement au lancement de l'API (environnement Development).

| Service | Adresse |
| --- | --- |
| Client Angular | http://localhost:4200 |
| API (Scalar : /scalar/v1) | http://localhost:5031 |
| Console Keycloak | http://localhost:8080 (admin / admin) |
| Seq (logs) | http://localhost:5341 |
| Kafka (broker) | localhost:9092 |

## Comptes de test (développement uniquement)
| Utilisateur | Mot de passe | Rôle |
| --- | --- | --- |
| alice | alice123 | admin |
| bob | bob123 | user |

## Droits par endpoint
| Méthode | Route | Rôle requis |
| --- | --- | --- |
| GET, POST, PUT | /api/products, /api/categories (et sous-routes) | user ou admin |
| DELETE | /api/products/{id}, /api/categories/{id} | admin |

## Tester l'API (PowerShell)
```powershell
$url = "http://localhost:8080/realms/onion/protocol/openid-connect/token"
$alice = (Invoke-RestMethod -Method Post -Uri $url -Body @{client_id="onion-cli"; grant_type="password"; username="alice"; password="alice123"}).access_token
$bob   = (Invoke-RestMethod -Method Post -Uri $url -Body @{client_id="onion-cli"; grant_type="password"; username="bob"; password="bob123"}).access_token

curl.exe -i http://localhost:5031/api/products                                                       # 401
curl.exe -i -H "Authorization: Bearer $alice" http://localhost:5031/api/products                     # 200
curl.exe -i -X DELETE -H "Authorization: Bearer $bob" http://localhost:5031/api/products/999         # 403
curl.exe -i -X DELETE -H "Authorization: Bearer $alice" http://localhost:5031/api/products/999       # 404
```
Les jetons expirent au bout de quelques minutes : relancer les deux premières lignes si besoin.

## Événements Kafka
Topic `product-events` : `ProductCreated`, `ProductUpdated`, `ProductDeleted`, en JSON, avec la clé = id du produit
(les événements d'un même produit restent dans l'ordre) et l'utilisateur Keycloak (`user`).
Si Kafka est arrêté, l'API continue de répondre : l'erreur de publication est journalisée.

Lire le topic en ligne de commande :
```powershell
docker exec -it onion-kafka /opt/kafka/bin/kafka-console-consumer.sh --bootstrap-server localhost:9092 --topic product-events --from-beginning --property print.key=true --property print.partition=true
```
Le consommateur de l'API (groupe `product-audit-service`) relit le topic et écrit, pour chaque événement, une ligne d'audit
`ProductUpdated : produit 8 (Audit test) par alice [partition 2, offset 1]`. Il confirme chaque message après traitement :
au redémarrage il reprend là où il s'était arrêté.

## Logs (Seq)
Chaque requête produit une ligne `HTTP {Méthode} {Chemin} => {Statut} en {durée} ms`
avec `CorrelationId`, `UserId`, `UserName` et `ClientId`. Filtres utiles :
`UserName = 'bob'`, `StatusCode = 403`, `SourceContext = 'Auth.Jwt'`, `SourceContext = 'Audit.Products'` (événements Kafka), `CorrelationId = '<valeur>'`.
Les fichiers JSON sont aussi écrits dans `src/WebApi/logs/`.

## Où se trouve quoi
- `src/WebApi/Program.cs` : Serilog (2 étapes), pipeline, authentification JwtBearer
- `src/WebApi/Extensions/AuthenticationExtensions.cs` : JwtBearer, journalisation des rejets, politiques
- `src/WebApi/Security/` : conversion des rôles Keycloak (`realm_access`) en rôles .NET
- `src/WebApi/Middleware/` : identifiant de corrélation, utilisateur dans les logs
- `src/Core/Application/Events/ProductEvent.cs` et `Interfaces/IProductEventPublisher.cs` : contrat de l'événement et port de publication
- `src/Infrastructure/Messaging/` : `KafkaProductEventPublisher` (producteur Confluent.Kafka) et `KafkaOptions`
- `src/WebApi/BackgroundServices/ProductEventsConsumer.cs` : consommateur Kafka (audit)
- `keycloak/realm-onion.json` : realm importé automatiquement (rôles, clients, utilisateurs)
- `src/Client/onion-client/src/app/core/` : `AuthService` (keycloak-js) et intercepteur du jeton

## Remarques
Mots de passe, mode `start-dev` de Keycloak et Seq sans authentification sont réservés au poste de développement.
