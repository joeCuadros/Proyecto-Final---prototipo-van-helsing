using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public sealed class Level2PaperPickup : MonoBehaviour
{
    public bool Collected { get; private set; }
    private Collider2D hitbox;

    private void Awake() => hitbox = GetComponent<Collider2D>();

    private void Update()
    {
        if (Collected || Time.timeScale <= 0f || Mouse.current == null ||
            !Mouse.current.leftButton.wasPressedThisFrame || !Camera.main || !SystemManager.Instance) return;
        if (Nivel1SprintButton.ConsumesAttackClick()) return;

        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        var floor = new Plane(Vector3.forward, transform.position);
        if (!floor.Raycast(ray, out float distance) || !hitbox.OverlapPoint(ray.GetPoint(distance))) return;

        Collected = true;
        if (AudioManager.Instance)
            AudioManager.Instance.PlaySFX(Resources.Load<AudioClip>("Cinematics/Audio/SFX_MagicReveal"));
        gameObject.SetActive(false);
        SystemManager.Instance.Victory();
    }
}
