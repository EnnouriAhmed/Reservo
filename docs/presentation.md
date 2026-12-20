# Présentation du 14 décembre — 10 minutes

Format imposé : **5 min de pitch** (le besoin, pas la technique) puis **5 min de démo** (ce que chaque rôle peut faire).

---

## Pitch (5 min)

### 1. Accroche (30 s)
> « Lundi, 9h55. Vous avez une visio client à 10h. La salle que vous aviez notée dans le fichier partagé est occupée… par une réunion qui n'est inscrite nulle part. Vous finissez dans le couloir, casque sur les oreilles. »

### 2. Le problème (1 min)
- Les salles se réservent par mail, sur un tableur partagé ou « en passant voir si c'est libre ».
- Conséquences : doubles réservations, salles bloquées « au cas où » puis jamais utilisées, temps perdu à chercher.
- Côté gestionnaire de site : aucune visibilité. Impossible de savoir quelles salles sont saturées et lesquelles dorment, donc impossible de décider (réaménager, équiper, rendre des m²).

### 3. Pour qui (30 s)
- **Les collaborateurs** : veulent une salle libre, adaptée (taille, visio, accès PMR), tout de suite.
- **Les gestionnaires de site / office managers** : veulent un parc à jour et des chiffres d'occupation.
- **Les visiteurs et nouveaux arrivants** : peuvent consulter les salles et leur planning sans compte.

### 4. La solution : Reservo (1 min 30)
- On cherche par besoin (« demain 10h–11h, 6 personnes, visio ») et on ne voit **que les salles libres**.
- On réserve en un clic, avec ses identifiants d'entreprise. Les doubles réservations sont **impossibles**.
- On annule en un clic : la salle redevient disponible pour les autres.
- Le planning est public mais **anonyme** : on voit qu'une salle est prise, pas par qui.
- Le gestionnaire gère le parc (salle en travaux = hors service) et suit le **taux d'occupation** de chaque salle.

### 5. La valeur (1 min)
- Pour le collaborateur : quelques secondes au lieu de plusieurs minutes et plus aucune mauvaise surprise.
- Pour l'organisation : moins de salles fantômes, des décisions immobilières appuyées sur des données réelles.
- Pour la sécurité : connexion d'entreprise (SSO), chacun ne voit et n'annule que ce qui le concerne.

### 6. Transition (10 s)
> « Le plus simple, c'est de vous montrer. Je suis Alice, j'ai besoin d'une salle pour demain matin. »

---

## Démo (5 min)

**Préparation, le matin même** (le jeu de démo se cale sur la date du jour, voir la checklist plus bas) : trois onglets en navigation privée, AppHost lancé, toutes les ressources *Running*.

| Temps | Qui | Action | Ce qu'on dit |
|---|---|---|---|
| 0:00 | Visiteur | Accueil → recherche « demain, 9h30–10h30, 6 personnes » | « Pas besoin de compte pour chercher. » |
| 0:30 | Visiteur | Page Salles : la **Salle Grace** n'apparaît pas, ajouter le filtre « Visioconférence » | « Seules les salles libres sur le créneau s'affichent. » |
| 1:00 | Visiteur | Ouvrir la fiche **Salle Grace** → bouton « Lendemain → » | « On voit qu'elle est prise de 9h à 10h30, mais pas par qui. » |
| 1:20 | Alice | Cliquer « Réserver cette salle » → **connexion Keycloak** (alice) | « Connexion avec le compte d'entreprise. » |
| 1:50 | Alice | Saisir 10h00–11h00, 12 participants → **erreurs** (capacité dépassée) | « La salle ne fait que 10 places : l'application le refuse. » |
| 2:15 | Alice | Corriger à 6 participants → **conflit** (chevauche 9h–10h30) | « Impossible de réserver un créneau déjà pris. » |
| 2:35 | Alice | Corriger à 10h30–11h30 → **confirmé**, arrivée sur « Mes réservations » | « C'est réservé. Je peux annuler ici si mes plans changent. » |
| 3:00 | Alice | Taper `/manage/rooms` dans la barre d'adresse → **Accès refusé** | « Alice est membre : la gestion lui est fermée, côté page comme côté API. » |
| 3:15 | Carla | Déconnexion → connexion **carla** (gestionnaire) : menu « Gestion » visible | « Carla gère le site. » |
| 3:35 | Carla | Réservations & occupation : taux par salle, **nom des auteurs**, annuler une réservation | « Elle voit qui réserve quoi et peut libérer une salle. » |
| 4:10 | Carla | Parc de salles → modifier **Box Hopper** → décocher « Réservable » | « Une salle en travaux sort du catalogue. » |
| 4:35 | Visiteur | Onglet visiteur → Salles : Box Hopper a disparu | « Effet immédiat pour tout le monde. » |
| 4:50 | — | Conclusion | « Trois rôles, trois niveaux d'accès, zéro double réservation. » |

**Plan B** : une vidéo de la démo enregistrée la veille (OBS ou équivalent), à lancer si Docker ou le réseau lâche.

---

## Checklist avant la démo

- [ ] Le matin même, recréer la base pour que les réservations de démo tombent sur les prochains jours ouvrés :
      arrêter l'AppHost, `docker volume rm reservo-sql-data`, relancer.
- [ ] Mots de passe d'alice, bob et carla définis, sans action requise ; secret client dans les user-secrets.
- [ ] Parcours complet testé une fois de bout en bout, **chronométré**.
- [ ] Vérifications d'accès (adaptées du TP) :

| Requête | Anonyme | Alice (`member`) | Carla (`manager`) |
|---|---|---|---|
| GET `/api/rooms` | 200 | 200 | 200 |
| POST `/api/bookings` valide | 401 | 201 | 201 |
| POST `/api/bookings` en conflit | 401 | 409 | 409 |
| DELETE réservation d'un autre | 401 | 403 | 204 |
| GET `/api/bookings` (toutes) | 401 | 403 | 200 |
| POST `/api/rooms` | 401 | 403 | 201 |

- [ ] Page protégée sans être connecté → redirection vers Keycloak ; page gestionnaire avec Alice → « Accès refusé ».
- [ ] Déconnexion → retour à l'accueil, puis page protégée → nouvelle connexion demandée.
- [ ] Aucun secret visible à l'écran (console Keycloak fermée, pas de user-secrets affichés).
- [ ] Zoom du navigateur à 125 % pour la lisibilité au projecteur.
