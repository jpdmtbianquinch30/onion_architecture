# Client Angular (CRUD Produits / Catégories)

Le dossier `onion-client-files/src` contient tout le code du CRUD. Il se copie
par-dessus un projet Angular fraîchement généré (ça évite tout souci de versions).

## 1. Générer le projet (PowerShell)

```powershell
cd OnionArchitecture\src\Client
ng new onion-client --routing --style=css --ssr=false --skip-tests --defaults
```

## 2. Copier le code du CRUD par-dessus

```powershell
Copy-Item -Path .\onion-client-files\src\* -Destination .\onion-client\src -Recurse -Force
Remove-Item .\onion-client-files -Recurse -Force
```

## 3. Lancer

Terminal 1 — base + API (profil http ou https, les deux écoutent sur le port 5031) :

```powershell
cd OnionArchitecture
docker compose up -d
dotnet run --project src\WebApi --launch-profile http
```

Terminal 2 — Angular :

```powershell
cd OnionArchitecture\src\Client\onion-client
ng serve
```

Ouvrir http://localhost:4200

## Notes

- L'URL de l'API est dans `src/app/core/api.config.ts` (`http://localhost:5031/api`).
- Le backend a été modifié (`Program.cs`) : CORS pour `http://localhost:4200`,
  et pas de redirection HTTPS en développement.
- Mot de passe PostgreSQL : `appsettings.json` utilise `Thiara3003.` alors que
  `docker-compose.yml` crée l'utilisateur avec `postgres`. Il faut que les deux
  correspondent (ou utilisez votre PostgreSQL local).
- L'API n'a pas de `PUT` pour les catégories : le CRUD catégories = liste, création, suppression.
