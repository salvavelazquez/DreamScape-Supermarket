using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager instancia;

    private int puntajeTotal = 0;
    public TextMeshProUGUI textoPuntaje;

    void Awake()
    {
        if (instancia == null)
        {
            instancia = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SumarPuntos(int puntos)
    {
        puntajeTotal += puntos;
        ActualizarTexto();
    }

    private void ActualizarTexto()
    {
        textoPuntaje.text = "Puntaje: " + puntajeTotal.ToString();
    }
}