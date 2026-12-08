using UnityEngine;

public class SunAndMoonMovement : MonoBehaviour
{
    Animator _animator;
    void Start()
    {
        _animator = GetComponent<Animator>();
    }


    public void AnimationsForSun()
    {
        _animator.SetBool("SunIsUp", true);
    }
    public void AnimationForMoon()
    {
        _animator.SetBool("SunIsUp", false);
    }
}

