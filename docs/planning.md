# Planning jusqu'au rendu

Dates clés : **présentation le lundi 14 décembre 2026**, **rendu final le lundi 21 décembre 2026**.

| Quand | Objectif | Fait quand… |
|---|---|---|
| **Lun 30/11 – mar 1/12** | Créer le dépôt GitHub **public**, pousser le code, `dotnet build` et `dotnet test` en local, corriger les éventuelles erreurs de compilation | La CI GitHub Actions est verte |
| **Mer 2/12** | Premier lancement Aspire, configuration Keycloak (mots de passe, secret client) | Connexion d'alice et carla OK |
| **Jeu 3 – ven 4/12** | Dérouler la checklist d'accès de `docs/presentation.md`, corriger les bugs trouvés | Tous les statuts attendus obtenus |
| **Sam 5 – dim 6/12** | Personnaliser : textes, données de démo, une petite fonctionnalité en plus si le temps le permet (voir idées ci-dessous) | Commit + CI verte |
| **Lun 7 – mar 8/12** | Écrire le pitch et les quelques visuels (3 à 5 diapositives maxi : problème, utilisateurs, solution, valeur) | Pitch tenu en 5 min chrono |
| **Mer 9/12** | Répéter la démo, enregistrer la **vidéo de secours** | Démo en moins de 5 min, vidéo prête |
| **Jeu 10 – ven 11/12** | Deux répétitions complètes (pitch + démo), devant quelqu'un si possible | 10 min tenues deux fois de suite |
| **Sam 12 – dim 13/12** | Marge : imprévus, sommeil | — |
| **Lun 14/12** | Matin : recréer la base, vérifier la checklist. **Présentation.** | — |
| **Mar 15 – ven 18/12** | Intégrer les retours, relire le code (nommage, commentaires, code mort), compléter le README | — |
| **Sam 19 – dim 20/12** | Vérification finale sur un clone propre en suivant **uniquement** le README | Lancement OK depuis zéro |
| **Lun 21/12** | Rendu : lien du dépôt public, tag `v1.0` | — |

## Idées d'amélioration (si le temps le permet, par ordre de rapport effort/effet)

1. **Formatage automatique** : ajouter CSharpier (`dotnet tool install csharpier`) et une étape `dotnet csharpier check .` dans la CI.
2. **Migrations EF Core** au lieu de `EnsureCreated` (`dotnet ef migrations add Initial`) : le schéma peut évoluer sans supprimer la base.
3. **Limite par membre** : au plus N réservations à venir par personne (règle dans `BookingService`, test d'intégration associé).
4. **Réservations récurrentes** (chaque lundi pendant 4 semaines), avec rejet si l'une des occurrences est en conflit.
5. **Tests Playwright** du parcours « rechercher → réserver → annuler ».
