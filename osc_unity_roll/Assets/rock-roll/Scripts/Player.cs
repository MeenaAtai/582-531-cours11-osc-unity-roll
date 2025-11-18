using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using extOSC;
public class Player : MonoBehaviour
{
    public extOSC.OSCReceiver oscReceiver;
    public static float Proportion(float value, float inputMin, float inputMax, float outputMin, float outputMax) { return Mathf.Clamp(((value - inputMin) / (inputMax - inputMin) * (outputMax - outputMin) + outputMin), outputMin, outputMax); }
    public float torqueForce = 1f;
    public float jumpForce = 5f;

    public float checkRadius = 0.1f;
    public LayerMask groundLayer;

    private Rigidbody2D rb;

    private int etatEnMemoire = 0;
    private int encodeurValeur = 0;

    // --- Nouveaux champs pour gérer la rotation de l'encodeur en delta ---
    private int lastEncodeurValeur = 0;    // valeur précédente reçue
    private float encoderTurn = 0f;        // accumulation du "tourne" de l'encodeur (appliqué comme couple)

    public float encoderSensitivity = 0.08f;

    public float encoderDamping = 0.85f;
    // --------------------------------------------------------------------

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        if (oscReceiver != null)
        {
            oscReceiver.Bind("/encodeur", TraiterEncodeur);
            oscReceiver.Bind("/etatBouton", TraiterBouton);
        }

        // initialisation pour éviter un grand delta à la première réception
        lastEncodeurValeur = encodeurValeur;
    }

    void TraiterEncodeur(OSCMessage message)
    {
        int newValue = message.Values[0].IntValue;

        // calculer delta entre la nouvelle valeur et la dernière reçue
        int delta = newValue - lastEncodeurValeur;

        // Si votre encodeur retourne une valeur cyclique (wrap), vous pouvez ajuster ici.
        // Exemple simple : si le delta est trop grand, on ignore le wrap.
        // (laisser simple pour la plupart des encodeurs matériels)
        if (delta != 0)
        {
            encoderTurn += delta * encoderSensitivity;
            lastEncodeurValeur = newValue;
        }

        encodeurValeur = newValue;
    }
    void TraiterBouton(OSCMessage message)
    {
        if (message == null || message.Values.Count == 0)
            return;

        var v = message.Values[0];
        bool isPressed = false;

        // --- interprétation automatique SANS switch ---
        string raw = v.Value.ToString().ToLower();

        if (raw == "true" || raw == "1")
            isPressed = true;
        else if (raw == "false" || raw == "0")
            isPressed = false;
        else
        {
            // Tentative si c'est du float ou int
            if (float.TryParse(raw, out float f))
                isPressed = f > 0.5f;
        }

        // Convertir en 0 ou 1
        int nouveauEtat = isPressed ? 1 : 0;

        // ---- SAUT uniquement sur transition 0 -> 1 ----
        if (etatEnMemoire == 0 && nouveauEtat == 1)
        {
            if (IsGrounded())
                rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
        }

        // Mise à jour mémoire
        etatEnMemoire = nouveauEtat;
    }



    void FixedUpdate()
    {
        // Roll left/right via clavier
        if (Input.GetKey(KeyCode.RightArrow))
        {
            rb.AddTorque(-torqueForce); // clockwise
        }
        if (Input.GetKey(KeyCode.LeftArrow))
        {
            rb.AddTorque(torqueForce); // counter-clockwise
        }

        // Appliquer le couple provenant de l'encodeur (delta)
        if (Mathf.Abs(encoderTurn) > 0.0001f)
        {
            // Le signe : positive -> sens donné par delta ; on inverse si besoin pour correspondre au contrôle souhaité
            rb.AddTorque(-encoderTurn * torqueForce);
            // amortir la valeur pour qu'elle décroisse progressivement
            encoderTurn *= encoderDamping;
            // éviter accumulation de très petites valeurs
            if (Mathf.Abs(encoderTurn) < 0.001f) encoderTurn = 0f;
        }
    }

    void Update()
    {
        // Jump
        // GetKeyDown() does not work in FixedUpdate()
        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            if (IsGrounded())
            {
                rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            }
        }
    }

    public bool IsGrounded()
    {
        float extraHeight = 0.1f;
        var col = GetComponent<CircleCollider2D>();
        if (col == null) return false;
        RaycastHit2D hit = Physics2D.Raycast(
            transform.position,
            Vector2.down,
            col.radius + extraHeight,
            groundLayer
        );
        return hit.collider != null;
    }
}