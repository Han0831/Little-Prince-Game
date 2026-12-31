using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputManager : MonoBehaviour
{
    [SerializeField] private GameObject player1Prefab;
    [SerializeField] private GameObject player2Prefab;

    [SerializeField] private Transform[] spawnPoints;

    [Header("Player Separation")]
    [SerializeField] private float maxHorizontalDistance = 12f;

    private List<PlayerInput> players = new List<PlayerInput>();
    private List<InputDevice> joinedDevices = new List<InputDevice>();
    private List<string> joinedControlSchemes = new List<string>();

    private const int maxPlayers = 2;

    private void Update()
    {
        if (players.Count >= maxPlayers)
            return;

        // =========================
        // PLAYER 1 - WASD
        // =========================

        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame &&
            !joinedControlSchemes.Contains("Keyboard"))
        {
            JoinPlayer(
                Keyboard.current,
                "Keyboard"
            );

            return;
        }

        // =========================
        // PLAYER 2 - ARROWS
        // =========================

        if (Keyboard.current != null &&
            Keyboard.current.enterKey.wasPressedThisFrame &&
            !joinedControlSchemes.Contains("Arrows"))
        {
            JoinPlayer(
                Keyboard.current,
                "Arrows"
            );

            return;
        }

        // =========================
        // GAMEPAD
        // =========================

        foreach (Gamepad gamepad in Gamepad.all)
        {
            if (gamepad.buttonNorth.wasPressedThisFrame &&
                !joinedDevices.Contains(gamepad))
            {
                JoinPlayer(
                    gamepad,
                    "Gamepad"
                );

                return;
            }
        }
    }

    private void LateUpdate()
    {
        LimitHorizontalDistance();
    }

    private void LimitHorizontalDistance()
    {
        if (players.Count < 2)
            return;

        Transform player1 = players[0].transform;
        Transform player2 = players[1].transform;

        float horizontalDistance =
            Mathf.Abs(
                player1.position.x -
                player2.position.x
            );

        if (horizontalDistance <= maxHorizontalDistance)
            return;

        float midpoint =
            (player1.position.x +
             player2.position.x) / 2f;

        float halfDistance =
            maxHorizontalDistance / 2f;

        if (player1.position.x < player2.position.x)
        {
            player1.position = new Vector3(
                midpoint - halfDistance,
                player1.position.y,
                player1.position.z
            );

            player2.position = new Vector3(
                midpoint + halfDistance,
                player2.position.y,
                player2.position.z
            );
        }
        else
        {
            player2.position = new Vector3(
                midpoint - halfDistance,
                player2.position.y,
                player2.position.z
            );

            player1.position = new Vector3(
                midpoint + halfDistance,
                player1.position.y,
                player1.position.z
            );
        }
    }

    private void JoinPlayer(
        InputDevice device,
        string controlScheme)
    {
        if (players.Count >= maxPlayers)
            return;

        // Don't allow the same gamepad to join twice
        if (device is Gamepad &&
            joinedDevices.Contains(device))
        {
            return;
        }

        // Don't allow the same control scheme twice
        if (joinedControlSchemes.Contains(controlScheme))
            return;

        GameObject prefab =
            players.Count == 0
            ? player1Prefab
            : player2Prefab;

        if (prefab == null)
        {
            Debug.LogError(
                "Player prefab is missing!"
            );

            return;
        }

        PlayerInput player =
            PlayerInput.Instantiate(
                prefab,
                controlScheme: controlScheme,
                pairWithDevice: device
            );

        players.Add(player);
        joinedDevices.Add(device);
        joinedControlSchemes.Add(controlScheme);

        PlayerController controller =
            player.GetComponent<PlayerController>();

        if (controller != null)
        {
            controller.SetLabel(
                "Player " + players.Count
            );
        }

        if (spawnPoints != null &&
            spawnPoints.Length > players.Count - 1)
        {
            player.transform.position =
                spawnPoints[players.Count - 1].position;
        }

        Debug.Log(
            "Player " +
            players.Count +
            " joined using " +
            controlScheme +
            " | Current scheme: " +
            player.currentControlScheme
        );
    }
}