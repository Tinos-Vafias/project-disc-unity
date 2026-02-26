using System;
using UnityEngine;

public class Goal : MonoBehaviour
{

    public GameObject player;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogError("Player not found in scene!");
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
        }
    }

    public float GetDistance()
    {
        //Debug.Log("Player is at: " + player.transform.position);
        return Mathf.Round(Vector3.Distance(transform.position, player.transform.position) * 100f) / 100f;
    }
}
