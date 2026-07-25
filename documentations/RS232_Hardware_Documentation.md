# Interface Matérielle (RS232 / USB Serial)

Ce document décrit l'architecture de la couche de communication matérielle d'OmniWeigh avec les indicateurs de pesage physiques (ponts-bascules, balances industrielles) utilisant les protocoles de port série RS-232 ou les adaptateurs USB-to-Serial.

---

## 1. Architecture de Communication Matérielle

OmniWeigh utilise une boucle de lecture asynchrone non-bloquante via `System.IO.Ports.SerialPort` encapsulée dans le `GenericAsciiBalanceDriver`. Ce composant garantit que le flux continu de données provenant de la bascule ne gèle jamais l'interface utilisateur.

### Diagramme de Flux de Données (Data Flow)

```mermaid
sequenceDiagram
    autonumber
    participant Scale as Indicateur de Pesage (Hardware)
    participant Port as SerialPort (Buffer I/O)
    participant Driver as GenericAsciiBalanceDriver
    participant Regex as Moteur Regex (Parser)
    participant VM as ViewModel (Accueil / Weighing)
    participant UI as Dispatcher WPF (UI Thread)

    loop Flux Continu (ex: 10 trames/sec)
        Scale->>Port: Envoie trame ASCII (Tx)
        Port->>Driver: stream.ReadAsync() accumule dans buffer
        Driver->>Driver: Détecte fin de ligne (\r\n)
        
        Driver->>Regex: ParseFrame(frame)
        Regex-->>Driver: Match (ST, GS, Valeur, Unité)
        
        Driver->>Driver: Convertit en double et type WeightReading
        Driver-->>VM: Invoke Event (WeightReadingReceived)
        
        VM->>UI: Dispatcher.InvokeAsync()
        UI-->>User: Met à jour LiveWeight (Écran LCD Vert)
    end
```

---

## 2. Spécification du Protocole & des Trames ASCII

Le `GenericAsciiBalanceDriver` est conçu pour interpréter le standard industriel ASCII, commun à la majorité des constructeurs (Ohaus, Mettler Toledo, Keli, Yaohua). 

La chaîne reçue est analysée via l'expression régulière (Regex) suivante :
`^(ST|US|OL)\s*,\s*(GS|NT)\s*,\s*([+-]?\s*\d*\.?\d+)\s*(kg|lb|g|t)`

### Structure typique d'une trame
**Exemple de trame valide :** `ST,GS,+00125.00kg\r\n`

| Segment | Valeurs Attendues | Signification Métier | Mappage Code |
| :--- | :--- | :--- | :--- |
| **Entête (Stabilité)** | `ST` (Stable)<br>`US` (Unstable)<br>`OL` (Overload) | Indique si le poids s'est stabilisé sur le plateau. Crucial pour éviter la fraude. | `ST` -> `isStable = true` |
| **Type de Poids** | `GS` (Gross)<br>`NT` (Net) | Précise s'il s'agit du poids brut ou du poids net (tare déduite par l'indicateur). | Ignoré (L'application calcule son propre Net). |
| **Valeur** | `+00125.00` | La valeur signée du poids mesuré. | Parsé via `double.TryParse(InvariantCulture)`. |
| **Unité** | `kg`, `g`, `lb`, `t` | L'unité de mesure. | Normalisé en minuscules. |
| **Terminaison** | `\r\n` (CR LF) | Marque la fin de la transmission continue. | Défini par `_serialPort.NewLine`. |

*Note : Un mécanisme de secours (fallback) est prévu pour interpréter des trames contenant uniquement des chiffres purs sans entête.*

---

## 3. Guide de Dépannage & Diagnostics Matériels (Troubleshooting)

Lors de la mise en place d'un pont-bascule, des erreurs de communication RS-232 peuvent survenir. Voici les procédures de résolution.

### 3.1. Problème : Valeurs erratiques ou caractères illisibles ("?@$#")
* **Cause :** Mauvaise configuration du *Baud Rate* (vitesse), de la Parité, ou des Bits d'arrêt entre OmniWeigh et l'indicateur.
* **Résolution :** 
  1. Ouvrir le menu "Paramètres" d'OmniWeigh.
  2. Vérifier que la configuration correspond exactement au manuel de l'indicateur de pesage (par défaut souvent : `9600` bauds, `8` Data Bits, Parité `None`, Stop Bits `1`).

### 3.2. Problème : Statut reste "Déconnectée" (Port introuvable ou Accès Refusé)
* **Cause :**
  * Le port COM spécifié est utilisé par un autre logiciel (hyperterminal, ancien logiciel de pesée).
  * Le câble USB ou RS232 est déconnecté.
* **Résolution :**
  1. Fermer toute autre application susceptible d'utiliser le port COM.
  2. Vérifier le Gestionnaire de Périphériques Windows (Device Manager) sous "Ports (COM & LPT)" pour s'assurer que le numéro de port correspond au profil matériel d'OmniWeigh.

### 3.3. Problème : Adaptateur USB-to-Serial non reconnu
* **Cause :** Pilote matériel (Driver) manquant pour les puces chinoises très répandues (CH340/CH341) ou FTDI.
* **Résolution :** 
  1. Windows Update ne trouvant pas toujours le CH340, télécharger le pilote OEM depuis le site du constructeur du câble.
  2. Une fois installé, le port virtuel (ex: `COM4`) apparaîtra dans Windows et pourra être sélectionné dans OmniWeigh.

### 3.4. Problème : Le port s'ouvre, mais aucun poids ne s'affiche
* **Cause :**
  * L'indicateur est configuré en mode "Sur demande" (Command/Poll) au lieu de "Transmission Continue" (Continuous Stream).
  * Les câbles Tx (Transmission) et Rx (Réception) sont inversés sur la prise DB9 (Broches 2 et 3).
* **Résolution :**
  1. Configurer l'indicateur physique pour envoyer le poids en continu.
  2. Utiliser un câble "Null Modem" (croisé) si nécessaire.
