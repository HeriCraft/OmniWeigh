# Module Business Intelligence (BI) & Rapports

Ce document détaille l'architecture et les fonctionnalités du module de **Business Intelligence (Rapports)**. Il explique comment les données brutes de pesée sont transformées en indicateurs clés de performance (KPI) stratégiques pour les gestionnaires de site, ainsi que les mécanismes de synchronisation et d'exportation.

---

## 1. Documentation Fonctionnelle (Guide BI)

Le tableau de bord décisionnel offre aux managers une vision claire des opérations sur le pont-bascule.

### 1.1. Les Indicateurs Clés de Performance (KPIs)
* **Volume Total Transporté (TotalVolume) :** La somme de tous les poids nets traités sur la période sélectionnée. Cet indicateur est vital pour suivre le tonnage journalier ou mensuel.
* **Nombre de Rotations (TotalSessions) :** Le nombre total de passages sur le pont-bascule. Cela reflète le trafic et l'occupation du site.
* **Top Produit (TopProduct) :** Le produit ou la matière première ayant généré le plus grand volume (en poids net).
* **Top Client (TopClient) :** Le client ou partenaire logistique ayant généré le plus d'activité.
* **Poids Moyen par Session (AverageWeightPerSession) :** Poids net moyen d'un camion ou d'un pesage. Utile pour détecter les surcharges ou les chargements sous-optimisés.

### 1.2. Exportations Exécutives (PDF & Excel / CSV)
Le module permet d'extraire la donnée analytique sous deux formats professionnels. Avant l'exportation, les opérateurs peuvent appliquer des **Filtres Multi-Axes** (multi-axis filters) pour cibler précisément les données : filtrage par Plage de Dates (Date Range), par Client, et par Produit.

* **Rapport Exécutif PDF :** Un document synthétique, prêt à être imprimé ou envoyé par e-mail, formaté avec le logo de l'entreprise. Il affiche les totaux agrégés (par Produit ou par Client) avec un rendu visuel net.
* **Extraction Excel / CSV (.xlsx) :** Permet une analyse plus profonde. Les données filtrées sont exportées sous forme de tableau formaté. Ce fichier CSV généré inclut toutes les métriques de base (Brut, Tare, Net, Référence) permettant aux analystes de créer leurs propres tableaux croisés dynamiques (TCD).

---

## 2. Documentation Technique & Architecture

L'architecture du module BI repose sur un pipeline de données asynchrone utilisant Entity Framework Core pour l'agrégation en base de données, évitant de charger des millions de lignes en mémoire.

### 2.1. Pipeline de Traitement BI (Diagramme de Séquence)

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant VM as RapportsViewModel
    participant AS as AnalyticsService / ReportExportService
    participant QS as ReportQueryService
    participant DB as EF Core (OmniDbContext)

    User->>VM: Sélectionne Date Range (ex: "Ce Mois")
    activate VM
    VM->>VM: Construit ReportFilter(StartDate, EndDate)
    
    alt Rafraîchissement des Graphiques
        VM->>AS: GetDashboardKpisAsync(filter)
        activate AS
        AS->>DB: Exécute les requêtes Count(), Sum(), Max()
        DB-->>AS: Retourne les métriques brutes
        AS-->>VM: Retourne DashboardKpiDto (Payload aggregé)
        deactivate AS
        VM->>User: Binding WPF (Mise à jour des Charts & KPIs)
    end
    
    User->>VM: Clique sur "Exporter (PDF/Excel)"
    VM->>AS: GeneratePdfReportAsync / GenerateExcelReportAsync
    activate AS
    AS->>QS: GetAggregatedReportAsync(filter)
    activate QS
    
    %% EF Core Aggregation
    QS->>DB: Compile la requête SQL GroupBy & Sum()
    DB-->>QS: Retourne les tuples agrégés depuis SQL
    QS->>QS: Mappe vers List<ReportAggregationDto>
    QS-->>AS: Retourne la payload
    deactivate QS
    
    AS->>AS: Rendu via Moteur PDF ou Flux binaire Excel
    AS-->>VM: Retourne le byte[] du Fichier
    deactivate AS
    
    VM->>User: Boîte de dialogue (Sauvegarde du fichier sur le disque)
    deactivate VM
```

### 2.2. Schémas de Données & Paramètres de Requêtes

#### DTO : Filtres de Requête (`ReportFilter`)
Objet utilisé pour filtrer toutes les requêtes du module BI avant l'agrégation SQL (clause `WHERE`).

| Propriété | Type | Description |
| :--- | :--- | :--- |
| `StartDate` | `DateTime?` | Borne inférieure temporelle (début de période). |
| `EndDate` | `DateTime?` | Borne supérieure temporelle (fin de période). |
| `ClientId` | `int?` | Filtre optionnel par identifiant Client. |
| `ProductId` | `int?` | Filtre optionnel par identifiant Produit. |
| `DocumentType` | `string?` | Filtre par nature du mouvement (BL, BS, FA). |
| `GroupBy` | `GroupByMode` | Spécifie l'axe d'agrégation : `ByProduct` (défaut) ou `ByClient`. |

#### DTO : Payload d'Agrégation (`ReportAggregationDto`)
Représente une ligne de résultat consolidée après un `GROUP BY` exécuté côté serveur SQL sur la table `WeighingHistory`.

| Propriété C# | Type SQL Généré | Description métier |
| :--- | :--- | :--- |
| `GroupName` | `NVARCHAR` | Le nom du Produit ou du Client servant d'axe d'analyse. |
| `Unit` | `INT` (Enum) | L'unité de mesure pour regrouper de manière cohérente (ex: KG). |
| `TotalPesees` | `COUNT(*)` | Le nombre total de pesées (rotations) pour ce groupe. |
| `PoidsBrutTotal`| `SUM(GrossWeight)` | La somme consolidée des poids bruts. |
| `TareTotal` | `SUM(Tare)` | La somme consolidée des tares. |
| `PoidsNetTotal` | `SUM(GrossWeight - Tare)` | La somme des poids nets réels (calculée dynamiquement en SQL). |
| `MoyennePoidsNet`| `AVG(GrossWeight - Tare)` | Le poids net moyen par rotation/camion. |

### 2.3. Schéma de Données CSV (Export Brut)
Lors de l'exportation Excel/CSV pour l'analyse, le fichier généré contient les données transactionnelles désagrégées avec les définitions explicites suivantes :

| Colonne CSV | Type de Donnée | Définition & Règle Métier |
| :--- | :--- | :--- |
| `WeighingReference` | Texte | Identifiant unique de la transaction de pesée (`PP-...`). |
| `ProductReference` | Texte | Code SKU ou Référence du produit pesé. |
| `ProductName` | Texte | Nom complet du produit. |
| `ClientName` | Texte | Nom du client rattaché à la session. |
| `GrossWeight` | Numérique | Poids total lu sur le pont-bascule (marchandise + contenant). |
| `TareWeight` | Numérique | Poids de l'emballage ou du contenant saisi (Tare autonome). |
| `NetWeight` | Numérique | Poids effectif de la marchandise calculé : `GrossWeight - TareWeight`. |
| `Unit` | Texte | L'unité (ex: KG, T). |
| `Timestamp` | Date/Heure | Horodatage de validation de la pesée. |
