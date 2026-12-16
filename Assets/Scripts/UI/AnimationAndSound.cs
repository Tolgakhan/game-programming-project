using System.Collections;
using UnityEngine;

public class AnimationAndSound : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] AudioClip[] AttackSFX;
    [SerializeField] AudioClip[] DefenceSFX;
    [SerializeField] AudioClip[] HitSFX;
    [SerializeField] AudioSource audioSource;
    private void Start()
    {
        animator.ResetTrigger("Punch");
        animator.ResetTrigger("DropKick");
        animator.ResetTrigger("MmaKick");
        animator.ResetTrigger("HeavyPunch");
        animator.ResetTrigger("Hurricane");
        animator.ResetTrigger("CenterBlock");
        animator.ResetTrigger("BodyBlock");
        animator.ResetTrigger("RightBlock");
        animator.ResetTrigger("OutwardBlock");
        animator.ResetTrigger("Dodge");
        animator.ResetTrigger("TakingHit");
        animator.ResetTrigger("Defeat");
        animator.ResetTrigger("Taunt");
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
                animator.SetTrigger("DropKick");
                audioSource.clip = AttackSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("DropKick");
                break;
            case 2:
                animator.SetTrigger("MmaKick");
                audioSource.clip = AttackSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("MmaKick");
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
                animator.SetTrigger("CenterBlock");
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("CenterBlock");
                break;
            case 1:
                animator.SetTrigger("BodyBlock");
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("BodyBlock");
                break;
            case 2:
                animator.SetTrigger("RightBlock");
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("RightBlock");
                break;
            case 3:
                animator.SetTrigger("OutwardBlock");
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("OutwardBlock");
                break;
            case 5:
                animator.SetTrigger("Dodge");
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("Dodge");
                break;

        }
        yield return null;
    }
    public void PlayDefenceSFX(int index)
    {
        switch (index)
        {
            case 0://block
                audioSource.clip = DefenceSFX[index];
                audioSource.Play();
                break;
            case 1://parry
                audioSource.clip = DefenceSFX[index];
                audioSource.Play();
                break;
            case 2://dodge
                audioSource.clip = DefenceSFX[index];
                audioSource.Play();
                break;

        }
    }
    public IEnumerator ProcessHurtAnS(int index)
    {

        switch (index)
        {
            case 0:
                animator.SetTrigger("TakingHit");
                audioSource.clip = HitSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("TakingHit");
                break;
            case 1:
                animator.SetTrigger("TakingHit");
                audioSource.clip = HitSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("TakingHit");
                break;
            case 2:
                animator.SetTrigger("TakingHit");
                audioSource.clip = HitSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("TakingHit");
                break;
            case 3:
                animator.SetTrigger("TakingHit");
                audioSource.clip = HitSFX[index];
                audioSource.Play();
                yield return new WaitForSeconds(1);
                animator.ResetTrigger("TakingHit");
                break;
            case 5:
                animator.SetTrigger("Defeat");
                break;



        }
        
        yield return null;
    }
}
