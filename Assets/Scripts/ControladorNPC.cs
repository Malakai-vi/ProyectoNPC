using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ControladorNPC : MonoBehaviour
{
    // 1. Definición de los estados de la FSM
    public enum EstadoNPC
    {
        Patrullar,
        Perseguir,
        Atacar
    }

    [Header("Estado Actual (Solo lectura)")]
    public EstadoNPC estadoActual;

    [Header("Configuración de Detección y Combate")]
    public float rangoDeteccion = 8f;
    public float rangoAtaque = 2.2f;
    public float tiempoEsperaPatrulla = 1.5f;
    public float tiempoEntreAtaques = 1.2f;

    [Header("Velocidades")]
    public float velocidadPatrulla = 3f;
    public float velocidadPersecucion = 5.2f;

    [Header("Feedback Visual")]
    public Color colorAtaque = Color.yellow; // Color al atacar (editable en el Inspector)

    [Header("Referencias")]
    public Transform[] puntosPatrulla;
    private Transform jugador;
    private NavMeshAgent agente;
    private Renderer renderizador;
    private Color colorOriginal;

    // Variables internas para controlar las corrutinas
    private int indicePuntoActual = 0;
    private bool esperandoEnPunto = false;
    private bool puedeAtacar = true;
    private Coroutine corrutinaActiva;

    void Start()
    {
        agente = GetComponent<NavMeshAgent>();
        renderizador = GetComponent<Renderer>();

        // Guardamos el color de tu material rojo original
        if (renderizador != null)
        {
            colorOriginal = renderizador.material.color;
        }

        GameObject objJugador = GameObject.FindGameObjectWithTag("Player");
        if (objJugador != null)
        {
            jugador = objJugador.transform;
        }
        else
        {
            Debug.LogError("No se encontró ningún objeto con el Tag 'Player'.");
        }

        // Iniciamos la máquina en el estado Patrullar
        CambiarEstado(EstadoNPC.Patrullar);
    }

    void Update()
    {
        if (jugador == null) return;

        float distanciaAlJugador = Vector3.Distance(transform.position, jugador.position);

        // 2. Evaluación de transiciones y ejecución del estado actual
        switch (estadoActual)
        {
            case EstadoNPC.Patrullar:
                ComportamientoPatrullar();

                // Condición de transición: Patrullar -> Perseguir
                if (distanciaAlJugador <= rangoDeteccion)
                {
                    CambiarEstado(EstadoNPC.Perseguir);
                }
                break;

            case EstadoNPC.Perseguir:
                ComportamientoPerseguir();

                // Condición de transición: Perseguir -> Atacar
                if (distanciaAlJugador <= rangoAtaque)
                {
                    CambiarEstado(EstadoNPC.Atacar);
                }
                // Condición de transición: Perseguir -> Patrullar
                else if (distanciaAlJugador > rangoDeteccion)
                {
                    CambiarEstado(EstadoNPC.Patrullar);
                }
                break;

            case EstadoNPC.Atacar:
                ComportamientoAtacar();

                // Condición de transición: Atacar -> Perseguir
                if (distanciaAlJugador > rangoAtaque)
                {
                    CambiarEstado(EstadoNPC.Perseguir);
                }
                break;
        }
    }

    // 3. Método centralizado para gestionar entradas y salidas de estado
    void CambiarEstado(EstadoNPC nuevoEstado)
    {
        // Detenemos corrutinas del estado anterior para evitar solapamientos
        if (corrutinaActiva != null)
        {
            StopCoroutine(corrutinaActiva);
            corrutinaActiva = null;
        }
        esperandoEnPunto = false;
        puedeAtacar = true;

        estadoActual = nuevoEstado;
        Debug.Log($"[FSM] Cambio de estado a: {estadoActual}");

        switch (estadoActual)
        {
            case EstadoNPC.Patrullar:
                agente.isStopped = false;
                agente.speed = velocidadPatrulla;
                if (renderizador != null) renderizador.material.color = colorOriginal; // Mantiene tu rojo
                IrAlSiguientePunto();
                break;

            case EstadoNPC.Perseguir:
                agente.isStopped = false;
                agente.speed = velocidadPersecucion;
                if (renderizador != null) renderizador.material.color = colorOriginal; // Mantiene tu rojo
                break;

            case EstadoNPC.Atacar:
                agente.isStopped = true;
                if (renderizador != null) renderizador.material.color = colorAtaque; // Cambia de color al atacar
                break;
        }
    }

    // --- LÓGICA DE CADA ESTADO ---

    void ComportamientoPatrullar()
    {
        if (puntosPatrulla.Length == 0 || esperandoEnPunto) return;

        // Comprobamos si el agente ha llegado a su destino actual
        if (!agente.pathPending && agente.remainingDistance <= 0.4f)
        {
            corrutinaActiva = StartCoroutine(EsperarYContinuarPatrulla());
        }
    }

    // Corrutina 1: Pausa en cada punto de patrulla antes de ir al siguiente
    IEnumerator EsperarYContinuarPatrulla()
    {
        esperandoEnPunto = true;
        yield return new WaitForSeconds(tiempoEsperaPatrulla);
        indicePuntoActual = (indicePuntoActual + 1) % puntosPatrulla.Length;
        IrAlSiguientePunto();
        esperandoEnPunto = false;
    }

    void IrAlSiguientePunto()
    {
        if (puntosPatrulla.Length == 0) return;
        agente.SetDestination(puntosPatrulla[indicePuntoActual].position);
    }

    void ComportamientoPerseguir()
    {
        agente.SetDestination(jugador.position);
    }

    void ComportamientoAtacar()
    {
        // El NPC gira suavemente para mirar al jugador mientras ataca
        Vector3 direccion = (jugador.position - transform.position).normalized;
        direccion.y = 0;
        if (direccion != Vector3.zero)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direccion), Time.deltaTime * 8f);
        }

        if (puedeAtacar)
        {
            corrutinaActiva = StartCoroutine(EjecutarAtaque());
        }
    }

    // Corrutina 2: Ejecuta un ataque y aplica un tiempo de recarga (cooldown)
    IEnumerator EjecutarAtaque()
    {
        puedeAtacar = false;
        Debug.Log("[NPC] ¡ATACANDO AL JUGADOR!");
        yield return new WaitForSeconds(tiempoEntreAtaques);
        puedeAtacar = true;
    }

    // 4. Gizmos visuales en el editor para ver los rangos de detección y ataque
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, rangoDeteccion);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rangoAtaque);
    }
}