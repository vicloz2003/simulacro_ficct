using UnityEngine;

// El extintor colgado en la pared. Con E el jugador lo recoge y pasa a tenerlo en la mano.
public class Extintor : Interactuable
{
    [SerializeField] UsoExtintor uso;

    public override void Interactuar()
    {
        uso.Equipar();
        gameObject.SetActive(false);
    }
}
