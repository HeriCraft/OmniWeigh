# Transformation des Drivers en Modules Dynamiques (Plugins)

La transformation des pilotes de balance (`GenericAscii`, `Mock`, etc.) en modules d'extension est une étape logique pour rendre l'architecture d'OmniWeigh complètement découplée et extensible. Cela permettra de distribuer de nouveaux drivers à l'avenir sans jamais avoir besoin de recompiler l'application principale.

> [!IMPORTANT]
> **Revue Utilisateur Requise**
> Avant que je ne commence à coder, veuillez lire ce plan et me donner votre accord pour procéder aux modifications structurelles.

## Questions Ouvertes (Open Questions)
- Avez-vous une préférence sur la méthode d'identification des drivers pour les lier aux paramètres (Settings) ? Actuellement, le fichier de configuration utilise un champ `DriverType` (ex: "GenericAscii"). Je propose d'ajouter une propriété `DriverId` ou `DriverType` directement dans l'interface `IBalanceDriver` pour que l'application puisse trouver le bon driver dynamiquement parmi la liste des plugins chargés.

## Modifications Proposées (Proposed Changes)

---

### 1. OmniWeigh.Contracts
Nous devons déplacer l'interface des balances et les modèles associés dans les contrats afin que les développeurs de modules puissent les implémenter sans dépendre du cœur (`Core`).

#### [NEW] `Hardware/IBalanceDriver.cs`
L'interface de base. Je vais y ajouter une propriété `DriverId` (ex: "GenericAscii") pour faciliter la sélection.

#### [NEW] `Hardware/WeightReading.cs`
L'enregistrement (record) utilisé par les événements de pesée.

#### [NEW] `Hardware/HardwareProfile.cs`
Le modèle de configuration matérielle (COM Port, BaudRate, etc.) utilisé par la méthode de connexion.

---

### 2. OmniWeigh.Core
Nettoyage des anciens fichiers qui étaient couplés en dur au cœur de l'application.

#### [DELETE] `Drivers/IBalanceDriver.cs`
#### [DELETE] `Drivers/GenericAsciiBalanceDriver.cs`
#### [DELETE] `Drivers/MockBalanceDriver.cs`
#### [DELETE] `Models/HardwareProfile.cs`

#### [MODIFY] `Services/IScaleDriverFactory.cs` & `ScaleDriverFactory.cs`
Mise à jour des namespaces.

---

### 3. Nouveaux Projets Plugins
Création des bibliothèques autonomes qui compileront directement dans le dossier `Modules/`.

#### [NEW] `OmniWeigh.Driver.GenericAscii` (Projet Plugin)
Contiendra :
- Le fichier `GenericAsciiBalanceDriver.cs`
- Un point d'entrée `GenericAsciiModule.cs` (implémentant `IModule` pour s'inscrire automatiquement dans le registre de dépendances de l'hôte).

#### [NEW] `OmniWeigh.Driver.Mock` (Projet Plugin)
Contiendra :
- Le fichier `MockBalanceDriver.cs`
- Un point d'entrée `MockModule.cs`.

---

### 4. OmniWeigh.Desktop
Modifications pour s'adapter à la nouvelle architecture décentralisée.

#### [MODIFY] `App.xaml.cs`
Au lieu d'utiliser un simple `if/else` couplé en dur pour instancier `GenericAsciiBalanceDriver` ou `MockBalanceDriver`, nous configurerons l'injection de dépendances pour requêter dynamiquement l'interface `IBalanceDriver` parmi les modules chargés, en se basant sur le `HardwareProfile.DriverType` sauvegardé dans les paramètres.

#### [MODIFY] `ViewModels/AccueilViewModel.cs` & `ViewModels/WeighingViewModel.cs`
Mise à jour des `using` namespaces pour pointer vers `OmniWeigh.Contracts.Hardware`.

## Plan de Vérification (Verification Plan)

### Vérification Automatisée
- `dotnet build` sur la solution entière pour valider l'absence d'erreurs de références.
- Vérification que les dossiers de sortie contiennent bien `OmniWeigh.Driver.Mock.dll` et `OmniWeigh.Driver.GenericAscii.dll` dans `Modules/`.

### Vérification Manuelle
- Le lancement de l'application affichera les nouveaux modules de drivers dans la liste des Extensions.
- Si je sélectionne "Mock" ou "GenericAscii" dans le fichier de config ou via l'interface, l'application devrait pouvoir démarrer la communication correctement.
