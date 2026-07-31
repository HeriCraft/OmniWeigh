# Module de Sécurité, Authentification & Audit (RBAC)

Ce document décrit l'architecture de sécurité d'OmniWeigh. Il couvre l'authentification des utilisateurs, le contrôle d'accès basé sur les rôles (RBAC), la gestion des comptes, et le système de journalisation (Audit Log) garantissant la traçabilité complète des opérations.

---

## 1. Guide Utilisateur & Manuel de Sécurité (Fonctionnel)

### 1.1. Authentification & Branding Dynamique
Lors de l'ouverture d'OmniWeigh, l'opérateur est accueilli par un écran de connexion sécurisé. 
* **Branding :** Cet écran charge dynamiquement l'identité visuelle de l'entreprise (Nom de l'entreprise ou Logo personnalisé) configurée lors de l'installation initiale (module Paramètres).
* **Workflow :** L'utilisateur saisit son identifiant et son mot de passe. Le système valide les accès et redirige l'utilisateur vers son tableau de bord personnalisé.

### 1.2. Matrice des Rôles & Permissions (RBAC)
Le système fonctionne selon un modèle d'accès hiérarchique :
* **SUPER_ADMIN :** Accès absolu à l'ensemble du système, configuration matérielle, gestion globale des licences et de toutes les entités.
* **ADMIN :** Accès complet aux opérations et à la gestion du personnel. 
  * Un **ADMIN** peut attribuer des **permissions granulaires** spécifiques aux comptes `USER` (ex: droit d'imprimer, droit d'accéder aux rapports).
  * ⚠️ **Privilège Exclusif :** La modification ou la suppression (Edit/Delete) des entités fondamentales (Clients, Produits, Véhicules) est strictement réservée au rôle `ADMIN`.
* **USER :** Accès standard pour les opérateurs de pont-bascule (saisie des pesées). 

### 1.3. Tableau de Bord Utilisateur (USER Dashboard)
À la connexion, un opérateur de type `USER` atterrit sur un écran d'accueil épuré :
* **Compteur du Jour :** Affiche uniquement ses propres statistiques (ex: nombre de pesées effectuées par lui-même aujourd'hui).
* **Flux d'Activité Personnel :** Un DataGrid listant les dernières transactions validées par cet utilisateur spécifique, permettant un suivi clair de sa propre activité.

### 1.4. Guide de Gestion des Utilisateurs
L'espace "Utilisateurs" (réservé aux Admins) permet d'administrer les accès :
* **Création :** Ajout de nouveaux opérateurs avec définition du rôle initial.
* **Changement de Rôles :** Élévation ou rétrogradation (Promote/Demote) des privilèges d'un compte.
* **Réinitialisation des Mots de Passe :** En cas d'oubli, l'Admin peut forcer un nouveau mot de passe.
* **Suspension / Réactivation :** Au lieu d'une suppression définitive (qui briserait l'historique), un compte peut être suspendu (`IsActive = false`), bloquant ainsi toute connexion future.

### 1.5. Journal d'Audit (Audit Log)
Le module **Journal** garantit la traçabilité anti-fraude. Il consigne chaque action majeure (Connexion, Création, Modification, Impression).
* **Opérationnel :** Les superviseurs peuvent consulter ce registre via une interface avec des filtres multi-critères (Plage de dates, Type d'action, Utilisateur ciblé).
* **Sécurité Inviolable :** Ce module est **strictement en lecture seule** dans l'application. Aucune interface ne permet d'éditer ou d'effacer une ligne du journal.

---

## 2. Spécifications Techniques & Sécurité

### 2.1. Note sur les Identifiants par Défaut (Seed)
Lors de l'installation et du premier déploiement de la base de données (Seed), OmniWeigh génère un compte administrateur système initial.
* **Identifiant :** `SIMEX`
* **Rôle :** `SUPER_ADMIN`
> [!WARNING]
> Il est impératif de modifier le mot de passe de ce compte lors du premier démarrage en production pour prévenir les accès non autorisés.

### 2.2. Visibilité des Journaux d'Audit (Diagramme)
L'accès aux données du journal d'audit est partitionné dynamiquement (Row-Level Security virtuel) en fonction du rôle de l'appelant.

```mermaid
flowchart TD
    A[Requête Historique / Audit] --> B{Rôle de l'Utilisateur ?}
    
    B -- USER --> C[Lecture Seule : Ses propres actions uniquement]
    B -- ADMIN --> D[Lecture Seule : Ses actions + Toutes les actions des USERs]
    B -- SUPER_ADMIN --> E[Visibilité Globale : TOUTES les actions du système]
    
    C --> F[(Base de données SQLite)]
    D --> F
    E --> F
```

### 2.3. Schémas de Données & Mécanismes de Sécurité

La persistance des accès et logs s'articule autour des tables suivantes via Entity Framework Core. Les mots de passe ne sont **jamais stockés en clair**, mais hachés via un algorithme cryptographique sécurisé (ex: **BCrypt** ou **PBKDF2**).

#### Table `Users` (Comptes Utilisateurs)
| Propriété C# | Contraintes SQL | Description métier |
| :--- | :--- | :--- |
| `Id` | `INT PK IDENTITY` | Clé primaire unique. |
| `Username` | `NVARCHAR (UNIQUE)` | Identifiant de connexion (Index unique pour éviter les doublons). |
| `PasswordHash` | `NVARCHAR` | Empreinte cryptographique du mot de passe (BCrypt/PBKDF2). |
| `Role` | `INT` (Enum) | Définit la hiérarchie : `0 = USER`, `1 = ADMIN`, `2 = SUPER_ADMIN`. |
| `IsActive` | `BOOLEAN` | Règle de sécurité : Un compte suspendu (`false`) ne peut pas passer l'authentification. |

#### Tables `Permissions` & `UserPermissions` (RBAC Granulaire)
| Table | Description de l'Entité |
| :--- | :--- |
| `Permissions` | Dictionnaire des privilèges (ex: `CanPrintTicket`, `CanExportCSV`, `CanEditClient`). |
| `UserPermissions` | Table de jonction (N:M). Clés étrangères composites (`UserId`, `PermissionId`). Gérée dynamiquement par l'ADMIN depuis l'UI. |

#### Table `AuditLogs` (Journalisation Inviolable)
| Propriété | Type SQL | Rôle et Protection |
| :--- | :--- | :--- |
| `LogId` | `INT PK` | Identifiant incrémental. |
| `UserId` | `INT` (FK) | L'utilisateur ayant déclenché l'action. |
| `ActionType` | `NVARCHAR` | Type standardisé (ex: `LOGIN`, `UPDATE_CLIENT`, `DELETE_PRODUCT`). |
| `TargetEntity` | `NVARCHAR` | La table ou l'objet impacté. |
| `Timestamp` | `DATETIME` | Horodatage serveur strict. |
| `Details` | `NVARCHAR` | Différentiel JSON ou texte brut de la modification. |

> [!IMPORTANT]
> **Protection EF Core :** Le repository en charge de `AuditLogs` n'expose aucune méthode `.Update()` ou `.Delete()`. Les requêtes (Queries) utilisent systématiquement `.AsNoTracking()` pour empêcher toute altération mémoire.
