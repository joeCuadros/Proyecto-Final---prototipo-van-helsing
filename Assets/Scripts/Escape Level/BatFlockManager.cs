
using System;
using System.Collections.Generic;
using UnityEngine;

public class BatFlockManager : MonoBehaviour
{
    [Header("Bandada")]
    [SerializeField] private BatFlockUnit batPrefab;
    [SerializeField] private Transform spawnCenter;
    [SerializeField] private int batCount = 10;
    [SerializeField] private float spawnRadius = 1.5f;
    [SerializeField] private float patrolRadius = 4f;

    [Header("Referencias")]
    [SerializeField] private Transform player;
    [SerializeField] private LayerMask obstacleLayer;

    [Header("Alertas")]
    [SerializeField] private float alertCooldown = 8f;


    [Header("Vigilancia de salida")]
    [SerializeField] private Transform exitWatchPoint;

    public bool HasExitWatchPoint =>
        exitWatchPoint != null;

    public Vector2 ExitWatchPosition =>
        exitWatchPoint != null
            ? (Vector2)exitWatchPoint.position
            : Center;


    public readonly List<BatFlockUnit> Bats =
        new List<BatFlockUnit>();

    public Transform Player => player;
    public LayerMask ObstacleLayer => obstacleLayer;
    public float PatrolRadius => patrolRadius;

    public Vector2 Center =>
        spawnCenter != null
            ? spawnCenter.position
            : transform.position;

    public event Action<Vector2> OnPlayerDetected;

    private float nextAlertTime;

    [Header("Busqueda y persecucion")]
    [SerializeField] private float pursuitMemory = 5f;

    [Header("Fase final - Se conectara al temporizador")]
    [SerializeField] private bool finalPhase = false;

    private float pursuitUntil;
    private Vector2 lastKnownPosition;

    public bool IsPursuing => Time.time < pursuitUntil;
    public Vector2 LastKnownPosition => lastKnownPosition;
    public bool FinalPhase => finalPhase;

    // Para conectarlo despues con el temporizador.
    public void SetFinalPhase(bool active)
    {
        finalPhase = active;
    }


    private void Start()
    {
        if (player == null)
        {
            GameObject found =
                GameObject.FindGameObjectWithTag("Player");

            if (found != null)
                player = found.transform;
        }

        if (batPrefab == null)
        {
            Debug.LogError("Asigna Bat Prefab.");
            return;
        }

        for (int i = 0; i < batCount; i++)
        {
            Vector2 position = Center;
            bool foundSpace = false;

            for (int attempt = 0; attempt < 30; attempt++)
            {
                Vector2 candidate =
                    Center +
                    UnityEngine.Random.insideUnitCircle *
                    spawnRadius;

                if (Physics2D.OverlapCircle(
                    candidate, 0.15f, obstacleLayer) == null)
                {
                    position = candidate;
                    foundSpace = true;
                    break;
                }
            }

            if (!foundSpace)
            {
                Debug.LogWarning(
                    "Sin espacio para un murciélago.");
                continue;
            }

            BatFlockUnit bat = Instantiate(
                batPrefab,
                position,
                Quaternion.identity,
                transform
            );

            bat.Initialize(this, i);
            Bats.Add(bat);
        }
    }


    public void ReportDetection(Vector2 playerPosition)
    {
        // Guardar la ultima posicion donde
        // realmente fue observado el jugador.
        lastKnownPosition = playerPosition;

        // Mantener la busqueda durante unos segundos.
        pursuitUntil = Time.time + pursuitMemory;

        // No repetir la alerta constantemente.
        if (Time.time < nextAlertTime)
            return;

        nextAlertTime = Time.time + alertCooldown;

        Debug.Log(
            "¡Bandada detecto a Van Helsing! " +
            "Ultima posicion: " + playerPosition
        );

        // Despues Dracula recibira esta alerta.
        OnPlayerDetected?.Invoke(playerPosition);
    }

}
