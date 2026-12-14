using UnityEngine;
using UnityEngine.InputSystem;
public class OliverHumanCharacter : MonoBehaviour
{
    private Animator anim;
    private bool isSwimming, isRiding, isCrouching;
    private int weaponMode;
    private void Awake() { CacheAnimator(); }
    private void OnEnable() { CacheAnimator(); }
    private void CacheAnimator()
    {
        anim = GetComponentInChildren<Animator>(true);
        if (anim != null)
        {
            anim.applyRootMotion = false;
            Transform oldRig = transform.Find("HumanRig");
            if (oldRig != null) { oldRig.gameObject.SetActive(false); Destroy(oldRig.gameObject); }
        }
        GameObject stray = GameObject.Find("OliverVisualRig");
        if (stray != null) { stray.SetActive(false); Destroy(stray); }
    }
    public void SetSwimmingState(bool s) { isSwimming = s; SyncStates(); }
    public void SetRidingState(bool r) { isRiding = r; SyncStates(); }
    public void SetPostureState(bool crouch, bool lie) { isCrouching = crouch; SyncStates(); }
    private void Update()
    {
        if (anim == null) CacheAnimator();
        if (anim == null || anim.runtimeAnimatorController == null) return;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.qKey.wasPressedThisFrame) weaponMode = (weaponMode + 1) % 3;
            if (Keyboard.current.digit1Key.wasPressedThisFrame) weaponMode = 0;
            if (Keyboard.current.digit2Key.wasPressedThisFrame) weaponMode = 1;
            if (Keyboard.current.digit3Key.wasPressedThisFrame) weaponMode = 2;
            if (Keyboard.current.cKey.wasPressedThisFrame) isCrouching = !isCrouching;
            if (Keyboard.current.zKey.wasPressedThisFrame) TryTrigger("Punch");
            if (Keyboard.current.xKey.wasPressedThisFrame) TryTrigger("Kick");
        }
        SyncStates();
    }
    private void SyncStates()
    {
        if (anim == null || anim.runtimeAnimatorController == null) return;
        foreach (var p in anim.parameters)
        {
            if (p.name == "Swimming") anim.SetBool("Swimming", isSwimming);
            else if (p.name == "RidingBike") anim.SetBool("RidingBike", isRiding);
            else if (p.name == "Crouching") anim.SetBool("Crouching", isCrouching);
            else if (p.name == "WeaponMode") anim.SetInteger("WeaponMode", weaponMode);
        }
    }
    private void TryTrigger(string n)
    {
        foreach (var p in anim.parameters)
            if (p.name == n && p.type == AnimatorControllerParameterType.Trigger) { anim.SetTrigger(n); return; }
    }
}
