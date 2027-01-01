using UnityEngine;

// Fait tourner un objet en continu (satellite autour de la Terre, ceinture d'astéroïdes...).
public class SimpleRotator : MonoBehaviour
{
    public Vector3 axis = Vector3.up;   // axe de rotation
    public float speed = 10f;           // degrés par seconde

    void Update()
    {
        transform.Rotate(axis.normalized, speed * Time.deltaTime, Space.Self);
    }
}
