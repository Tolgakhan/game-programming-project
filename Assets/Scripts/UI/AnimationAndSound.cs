using System.Collections;
using UnityEngine;

public class AnimationAndSound : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] AudioClip[] AttackSFX;
    [SerializeField] AudioClip[] DefenceSFX;
    [SerializeField] AudioSource audioSource;
    private void Start()
    {
        
    }

    public void TestAttackAns(int index)
    {
        StartCoroutine(ProcessAttackAnS(index));
    }
    public void TestDefenceAns(int index)
    {
        StartCoroutine(ProcessDefenceAnS(index));
    }

    public IEnumerator ProcessAttackAnS(int index)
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
                animator.SetTrigger("Punch");
                audioSource.clip = AttackSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("Punch");
                break;
            case 2:
                animator.SetTrigger("Punch");
                audioSource.clip = AttackSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("Punch");
                break;
            case 3:
                animator.SetTrigger("HeavyPunch");
                audioSource.clip = AttackSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("HeavyPunch");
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
    
    public IEnumerator ProcessDefenceAnS(int index)
    {

        switch (index)
        {
            case 0:
                animator.SetTrigger("Dodge");
                audioSource.clip = DefenceSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("Dodge");
                break;
            case 1:
                animator.SetTrigger("Dodge");
                audioSource.clip = DefenceSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("Dodge");
                break;
            case 2:
                animator.SetTrigger("Dodge");
                audioSource.clip = DefenceSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("Dodge");
                break;
            case 3:
                animator.SetTrigger("Dodge");
                audioSource.clip = DefenceSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("Dodge");
                break;
            case 4:
                animator.SetTrigger("Dodge");
                audioSource.clip = DefenceSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("Dodge");
                break;
            case 5:
                animator.SetTrigger("Dodge");
                audioSource.clip = DefenceSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("Dodge");
                break;

        }
        
        yield return null;
    }
}
