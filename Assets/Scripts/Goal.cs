using System;
using UnityEngine;

public class Goal : MonoBehaviour
{

    public GameObject player;

    [Tooltip("The GoalCanvas shown when a disc hits the goal. Left empty, it's looked up in the scene at Start.")]
    public GameObject goalCanvas;

    private bool _scored;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogError("Player not found in scene!");
        }

        if (goalCanvas == null)
        {
            // The canvas starts disabled, so it has to be searched for with inactive objects
            // included - the ordinary lookup skips it entirely.
            GoalCanvasUI ui = FindFirstObjectByType<GoalCanvasUI>(FindObjectsInactive.Include);
            if (ui != null)
            {
                goalCanvas = ui.gameObject;
            }
            else
            {
                Debug.LogError("GoalCanvas not found in scene!");
            }
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.CompareTag("Disc"))
        {
            Debug.Log("GOOOOAL");
            ShowGoalCanvas();
        }
    }

    // Same handling if the goal's collider is ever switched to a trigger.
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Disc"))
        {
            Debug.Log("GOOOOAL");
            ShowGoalCanvas();
        }
    }

    private void ShowGoalCanvas()
    {
        // A disc can rattle around the basket and register several contacts; only the first
        // one should bring the canvas up.
        if (_scored || goalCanvas == null)
        {
            return;
        }

        _scored = true;
        goalCanvas.SetActive(true);
    }

    public float GetDistance()
    {
        //Debug.Log("Player is at: " + player.transform.position);
        return Mathf.Round(Vector3.Distance(transform.position, player.transform.position) * 100f) / 100f;
    }
}
