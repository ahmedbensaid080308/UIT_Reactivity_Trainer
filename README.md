# Reactivity Trainer: Allenamento AR per il Tempo di Reazione

**Reactivity Trainer** è un'applicazione di Realtà Aumentata (AR) creata per migliorare il tempo di reazione e la coordinazione, utilizzando una comune webcam e senza necessità di hardware dedicato (visori VR).

Il sistema proietta guantoni virtuali e bersagli dinamici, offrendo un'esperienza di allenamento personalizzata e accessibile.

## Architettura del Sistema

Il progetto è strutturato in un modello **Client-Server** che comunica via rete locale tramite protocollo UDP per garantire bassa latenza.

| Componente | Tecnologia | Ruolo |
| :--- | :--- | :--- |
| **Backend** | Python, MediaPipe | Acquisizione video, tracciamento in tempo reale dei movimenti (mani e corpo) e serializzazione dei dati. |
| **Frontend** | Unity (C\#) | Logica di gioco, rendering della scena AR (guantoni, bersagli, UI) e gestione dell'esperienza utente. |

## Setup e Installazione

Il progetto richiede l'esecuzione contemporanea del Backend (tracciamento) e del Frontend (gioco).

### 1\. Backend (Python)

1.  **Clona il repository:** `git clone https://github.com/ahmedbensaid080308/UIT_PROJECT.git`
2.  **Installa le dipendenze:**
    ```bash
    pip install opencv-python mediapipe numpy
    ```
3.  **Avvia:** `python HandTracker.py`

### 2\. Frontend (Unity)

1.  Apri il progetto in Unity Hub.
2.  Carica la `MainScene`.
3.  Avvia la scena in modalità Play.

## Contributi

Sviluppato da: Ahmed Bensaid e Leonardo Piras.
