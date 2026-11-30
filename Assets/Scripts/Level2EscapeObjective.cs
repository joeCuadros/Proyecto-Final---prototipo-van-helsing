using TMPro;
using UnityEngine;

public sealed class Level2EscapeObjective : MonoBehaviour
{
    [SerializeField] private Level2PaperPickup paper;
    [SerializeField] private TMP_Text objectiveLabel;
    private bool completed;

    private void LateUpdate()
    {
        if (!objectiveLabel || !paper || completed || !LevelManager.Instance || !LevelManager.Instance.AllEnemiesDefeated)
            return;

        string hint = paper.Collected ? "Cruza la puerta sur" : "Recoge el pergamino";
        if (objectiveLabel.text == hint) return;
        objectiveLabel.fontSize = 27f;
        objectiveLabel.text = hint;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (completed || !paper || !paper.Collected || !LevelManager.Instance || !LevelManager.Instance.AllEnemiesDefeated)
            return;
        var player = other.GetComponentInParent<PlayerStats>();
        if (!player || player.CurrentHealth <= 0 || !SystemManager.Instance) return;

        completed = true;
        SystemManager.Instance.Victory();
    }
}
