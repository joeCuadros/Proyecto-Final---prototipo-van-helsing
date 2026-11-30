using TMPro;
using UnityEngine;

public sealed class Level2EscapeObjective : MonoBehaviour
{
    [SerializeField] private Level2PaperPickup paper;
    [SerializeField] private TMP_Text objectiveLabel;
    public Level2PaperPickup Paper => paper;

    private void Awake()
    {
        if (paper) paper.gameObject.SetActive(false);
    }

    private void Start()
    {
        if (LevelManager.Instance) LevelManager.Instance.EnemyDefeated += OnEnemyDefeated;
    }

    private void OnDestroy()
    {
        if (LevelManager.Instance) LevelManager.Instance.EnemyDefeated -= OnEnemyDefeated;
    }

    private void OnEnemyDefeated(AIBase enemy)
    {
        if (!paper || paper.Collected || !LevelManager.Instance.AllEnemiesDefeated) return;

        paper.transform.SetPositionAndRotation(enemy.transform.position, Quaternion.Euler(0f, 0f, -19f));
        paper.transform.localScale = Vector3.one * .68f;
        paper.gameObject.SetActive(true);
        if (objectiveLabel)
        {
            objectiveLabel.fontSize = 23f;
            objectiveLabel.text = "Haz clic en el pergamino";
        }
    }
}
