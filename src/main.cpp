#include <Arduino.h>
#include <M5_Encoder.h>
#include <MicroOscSlip.h>

M5_Encoder myEncoder;
unsigned long monChronoDepart ; // À DÉPLACER au début du code avec les autres variables globales
MicroOscSlip<128> monOsc(&Serial);


void setup() {
  Serial.begin(115200);
  Wire.begin();
  myEncoder.begin();

}

void loop() {
  
  if ( millis() - monChronoDepart >= 50 ) { 
    monChronoDepart = millis(); 
    
    // ici le code est ralenti
    // ... METTRE ici le code à ralentir

    // Mise à jour des valeurs de l'encodeur. 
    // Doit être appelé régulièrement.
    // Doit être appelé avant de lire les valeurs.
    myEncoder.update();

    // Lecture de la rotation de l'encodeur
    int valeurEncodeur = myEncoder.getEncoderRotation();

     // Lecture du bouton 
    int etatBouton = myEncoder.getButtonState();


    // Lecture du changement depuis la dernière lecture
    int changementEncodeur = myEncoder.getEncoderChange();

    if (changementEncodeur > 0) {
      // Rotation horaire → LED droite ON
      myEncoder.setLEDColorRight( 255, 0, 255 ); //mauve
      myEncoder.setLEDColorLeft(0, 0, 0);       
    } else if (changementEncodeur < 0) {
      // Rotation anti-horaire → LED gauche ON
      myEncoder.setLEDColorLeft( 0, 255, 255 ); //turquoise
      myEncoder.setLEDColorRight(0, 0, 0);
    }

    monOsc.sendInt("/encodeur", valeurEncodeur);// comme l'envoi des messages OSC
    monOsc.sendInt("/etatBouton", etatBouton);// comme l'envoi des messages OSC

  }
}


    