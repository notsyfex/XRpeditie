using UnityEngine;

public class ThrowingFoodScript : MonoBehaviour
{
    public GameObject FoodPrefab; // The food prefab to be thrown
    public Animator ThrowingAnimation; // The animator for the throwing animation
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetButtonDown("Fire1"))
        {
            ThrowingAnimation.SetTrigger("Throw");
        }
    }
}
