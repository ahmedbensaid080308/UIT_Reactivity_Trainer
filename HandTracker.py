import cv2
import mediapipe as mp
import socket

# --- Impostazioni ---
UDP_IP = "127.0.0.1"
UDP_PORT = 5052

# --- Inizializzazione ---
sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
mp_pose = mp.solutions.pose
pose = mp_pose.Pose(min_detection_confidence=0.5, min_tracking_confidence=0.5)
mp_hands = mp.solutions.hands
hands = mp_hands.Hands(max_num_hands=2, min_detection_confidence=0.3, min_tracking_confidence=0.5) # Riportiamo la confidenza a 0.5
mp_drawing = mp.solutions.drawing_utils
cap = cv2.VideoCapture(0)

while cap.isOpened():
    success, image = cap.read()
    if not success:
        continue
    
    image = cv2.flip(image, 1)
    image_rgb = cv2.cvtColor(image, cv2.COLOR_BGR2RGB)
    
    # --- Esegui i modelli ---
    pose_results = pose.process(image_rgb)
    hand_results = hands.process(image_rgb)

    # --- NUOVA LOGICA IBRIDA ---
    
    # Dati finali da inviare, che popoleremo in modo intelligente
    final_pose_data = ""
    final_hand_left_data = ""
    final_hand_right_data = ""

    # 1. Estrai i dati del corpo (la nostra base stabile)
    if pose_results.pose_landmarks:
        final_pose_data += "POSE|"
        for landmark in pose_results.pose_landmarks.landmark:
            final_pose_data += f'{landmark.x};{landmark.y};{landmark.z};{landmark.visibility}|'
        
        mp_drawing.draw_landmarks(image, pose_results.pose_landmarks, mp_pose.POSE_CONNECTIONS)
        
        # PRE-POPOLIAMO I DATI DELLE MANI CON I DATI MENO PRECISI DEL MODELLO POSE
        # Questo è il nostro fallback!
        
        # Polso Sinistro (reale) = Destro (specchiato)
        wrist_right = pose_results.pose_landmarks.landmark[mp_pose.PoseLandmark.RIGHT_WRIST]
        final_hand_right_data = f"HAND_RIGHT|{wrist_right.x};{wrist_right.y};{wrist_right.z}|"

        # Polso Destro (reale) = Sinistro (specchiato)
        wrist_left = pose_results.pose_landmarks.landmark[mp_pose.PoseLandmark.LEFT_WRIST]
        final_hand_left_data = f"HAND_LEFT|{wrist_left.x};{wrist_left.y};{wrist_left.z}|"

    # 2. Ora, se il modello HANDS trova qualcosa di MEGLIO, lo SOVRASCRIVIAMO
    if hand_results.multi_hand_landmarks:
        for i, hand_landmarks in enumerate(hand_results.multi_hand_landmarks):
            handedness = hand_results.multi_handedness[i].classification[0].label
            
            # Prepara la stringa di dati dettagliati dalla mano
            detailed_hand_data = ""
            for landmark in hand_landmarks.landmark:
                detailed_hand_data += f'{landmark.x};{landmark.y};{landmark.z}|'

            # Sovrascrivi il dato del polso (fallback) con i dati dettagliati (priorità)
            if handedness == "Left": # Sinistra reale = Destra specchiata
                final_hand_right_data = "HAND_RIGHT|" + detailed_hand_data
            elif handedness == "Right": # Destra reale = Sinistra specchiata
                final_hand_left_data = "HAND_LEFT|" + detailed_hand_data

            mp_drawing.draw_landmarks(image, hand_landmarks, mp_hands.HAND_CONNECTIONS)

    # --- Fine Logica Ibrida ---

    # Unisci tutti i dati e invia
    data_to_send = final_pose_data + final_hand_left_data + final_hand_right_data
    if data_to_send:
        sock.sendto(data_to_send.encode(), (UDP_IP, UDP_PORT))

    cv2.imshow('Python MediaPipe Hybrid Tracking', image)
    if cv2.waitKey(5) & 0xFF == 27:
        break

cap.release()
cv2.destroyAllWindows()
