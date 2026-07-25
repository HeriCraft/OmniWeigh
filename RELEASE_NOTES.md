# 🚀 OmniWeigh - Notes de Version (Release Notes)

## 📌 Version 1.1.0 - "Architectural Mastery & BI Edition"
*Date de publication : 22 Juillet 2026*

Cette mise à jour majeure se concentre sur l'amélioration de l'expérience utilisateur sur le terrain (UX), l'optimisation des architectures asynchrones et l'introduction du très attendu module de Business Intelligence. L'intégralité du code a également été minutieusement documentée pour garantir une passation fluide et une robustesse à toute épreuve.

### ✨ Nouvelles Fonctionnalités & Améliorations

#### 📊 1. Nouveau Module : Business Intelligence (Rapports)
Les gestionnaires de site disposent désormais d'un centre décisionnel complet pour analyser le trafic du pont-bascule.
* **Tableau de bord dynamique :** Visualisation immédiate des indicateurs clés (Volume Total, Nombre de Rotations, Poids Moyen, Top Client, Top Produit).
* **Génération de Rapports Exécutifs :** Exportation en un clic de rapports synthétiques au format **PDF** (avec logos et graphiques) pour la direction.
* **Extraction des données brutes :** Exportation des historiques filtrés au format **Excel (.xlsx)** pour une analyse approfondie via Tableaux Croisés Dynamiques (TCD).
* *Documentation technique associée : [Rapports_BI_Documentation.md](documentations/Rapports_BI_Documentation.md)*

#### 🏠 2. Refonte du Tableau de Bord (Accueil)
L'écran d'accueil a été repensé pour être un véritable centre de commandement ergonomique et ultra-rapide.
* **Lancement Rapide (F2) :** Démarrage d'une nouvelle session de pesée instantanément via le bouton principal ou la touche `F2`.
* **Diagnostic Matériel en temps réel :** Ajout d'indicateurs visuels (LEDs) vérifiant l'état de connexion du pont-bascule (Port COM) et le statut du Spooler d'impression Windows (Prêt / Hors Ligne).
* **Lecture du poids en direct :** Un afficheur digital permet de lire le poids sur la bascule directement depuis l'écran d'accueil sans ouvrir de session.
* **Activité Récente & Métriques du jour :** Suivi instantané des dernières rotations (avec fonctions de réimpression rapide) et des cumuls journaliers.
* *Documentation technique associée : [Accueil_Documentation.md](documentations/Accueil_Documentation.md)*

#### ⚖️ 3. Workflow de Pesée "Sans Pause" (No-Pause)
* **Fluidité Opérationnelle :** Le processus de "Prise de Poids" a été optimisé pour un enchaînement rapide des camions sans rechargement de l'interface.
* **Traçabilité :** Génération automatique et infaillible des numéros de Bons de Livraison (BL) et des références de pesée (PP).
* *Documentation technique associée : [PriseDePoids_Documentation.md](documentations/PriseDePoids_Documentation.md)*

### 🛠️ Correctifs & Optimisations Architecturales

* **⚡ Synchronisation Dynamique des Données (Fix) :** 
  Fini le rafraîchissement manuel de l'historique ! Implémentation d'un Event Broker local via `WeakReferenceMessenger`. Lorsqu'une pesée est validée, l'UI est mise à jour instantanément de manière asynchrone sans bloquer le thread principal.
  *Documentation technique associée : [DataSynchronization_Documentation.md](documentations/DataSynchronization_Documentation.md)*
* **⚙️ Centralisation des Paramètres (Single Source of Truth) :**
  Mise en place du `ConfigurationRegistry` pour unifier la gestion des profils matériels (Ports COM, Baud Rate) et des informations de l'entreprise (pour les en-têtes de tickets).
  *Documentation technique associée : [Parametres_Documentation.md](documentations/Parametres_Documentation.md)*

---

### 📖 Centralisation Documentaire
Tous les modules métiers (Prise de Poids, Paramètres, BI, Accueil) possèdent désormais une documentation technique et fonctionnelle dédiée dans le dossier `documentations/`.
Le fichier `README.md` a été restructuré pour servir de hub central renvoyant vers ces spécifications (incluant des schémas de séquence Mermaid.js détaillés).
