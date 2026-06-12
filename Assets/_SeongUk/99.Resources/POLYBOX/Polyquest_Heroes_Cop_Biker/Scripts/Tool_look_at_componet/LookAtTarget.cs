using System.Collections;
using System.Collections.Generic;
using UnityEngine;
// This complete script can be attached to a SpotLight to make it
// continuously point at another object.

[ExecuteInEditMode]
public class LookAtTarget : MonoBehaviour
{
    public Transform target;

    void Update()
    {
        // Rotate the SpotLight every frame so it keeps looking at the target
        transform.LookAt(target);

        // Same as above, but setting the worldUp parameter to Vector3.left in this example turns the SpotLight on its side
        transform.LookAt(target, Vector3.left);
    }
    
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, target.position);
    }
}
