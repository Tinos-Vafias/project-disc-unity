using UnityEngine;
using TMPro;
public class GameInfo : MonoBehaviour
{

    public GameObject tempGoal;
    private int hole = 1;
    private int par = 3;
    private float feet = 0;
    private int dthrow = 1;
    
    public TextMeshProUGUI holeTxt;
    public TextMeshProUGUI parTxt;
    public TextMeshProUGUI feetTxt;
    public TextMeshProUGUI throwTxt;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Goal goal = tempGoal.GetComponent<Goal>();
        if (goal != null)
        {
            feet = goal.GetDistance();
        }
        
        
        
        holeTxt.text = "Hole:" + hole;
        parTxt.text = "Par:" + par;
        feetTxt.text = "Feet:" + feet;
        throwTxt.text = "Throw:" + dthrow;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public void IncrementThrow()
    {
        dthrow++;
    }

    public void UpdateFeet(float newFeet)
    {
        //Debug.Log("New feet: " + newFeet);
        feet = newFeet;
    }

    public void RefreshUI()
    {
        // Goal goal = tempGoal.GetComponent<Goal>();
        // if (goal != null)
        // {
        //     feet = goal.GetDistance();
        // }
        
        //Debug.Log("updating statistics" + dthrow + " "+ feet);
        holeTxt.text = "Hole:" + hole;
        parTxt.text = "Par:" + par;
        feetTxt.text = "Feet:" + feet;
        throwTxt.text = "Throw:" + dthrow;
    }


}
