using System.Collections;
using UnityEngine;

public class GeneradorAlimentos : MonoBehaviour
{
    public GameObject[] prefabsAlimentos; // Asignale los prefabs en el inspector
    private float intervalo = 2f;
    void Start()
    {
        StartCoroutine(GenerarAlimentosPeriodicamente());
    }
    // Update is called once per frame
    public void GenerarAlimento()
    {
        int index = Random.Range(0, prefabsAlimentos.Length);
        GameObject nuevoAlimento = Instantiate(prefabsAlimentos[index], transform.position, Quaternion.identity);

        Alimentos alimento = nuevoAlimento.GetComponent<Alimentos>();
        alimento.CaerObjeto();
    }
    IEnumerator GenerarAlimentosPeriodicamente()
    {
        while (true)
        {
            GenerarAlimento();
            yield return new WaitForSeconds(intervalo);
        }
    }
}
