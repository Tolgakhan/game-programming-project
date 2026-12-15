using System.Collections;
using UnityEngine;

public class PlayerAnimator_sc : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] AudioClip[] AttackSFX;
    [SerializeField] AudioSource audioSource;
    private void Start()
    {
        
    }
    public IEnumerator AnimationWait(int index)
    {

        switch (index)
        {
            case 0:
                animator.SetTrigger("Punch");
                audioSource.clip = AttackSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("Punch");
                break;
            case 1:
                animator.SetTrigger("Dodge");
                audioSource.clip = AttackSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("Dodge");
                break;
            case 2:
                animator.SetTrigger("Taunt");
                audioSource.clip = AttackSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("Taunt");
                break;
            case 3:
                animator.SetTrigger("HeavyPunch");
                audioSource.clip = AttackSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("HeavyPunch");
                break;
            case 4:
                animator.SetTrigger("Hurricane");
                audioSource.clip = AttackSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("Hurricane");
                break;
            case 5:
                animator.SetTrigger("Hurricane");
                audioSource.clip = AttackSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("Hurricane");
                break;

        }
        
        yield return null;
    }
}
