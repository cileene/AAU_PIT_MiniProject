using UnityEngine;
using UnityEngine.InputSystem;

public class AnimationController : MonoBehaviour
{
    public InputActionProperty grabAction;
    public InputActionProperty triggerAction;
    public InputActionProperty ScrollAction;
    
    public Animator myAnimator;
    
    private void Update()
    {
        float grabValue = grabAction.action.ReadValue<float>();
        myAnimator.SetFloat("grab", grabValue);
        
        float triggerValue = triggerAction.action.ReadValue<float>();
        myAnimator.SetFloat("trigger", triggerValue);
        
        Vector2 ScrollVector = ScrollAction.action.ReadValue<Vector2>();
        float ScrollValue = ScrollVector.y;
        myAnimator.SetFloat("scroll", ScrollValue);
    }
}
