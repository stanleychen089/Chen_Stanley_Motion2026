using UnityEngine;

public class PushableBoxes : MonoBehaviour
{
    public Rigidbody2D boxRB;
    public float raycastDistance;
    public float pushForce;
    public LayerMask pushLayerMask;
    public LayerMask dragLayerMask;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        Debug.DrawRay(transform.position, Vector2.left * raycastDistance, Color.red);
        Debug.DrawRay(transform.position, Vector2.right * raycastDistance, Color.red);

    }
    void FixedUpdate()
    {
        //Raycast on left side of box
        RaycastHit2D leftHit = Physics2D.Raycast(transform.position, Vector2.left, raycastDistance, pushLayerMask);

        //Move box if player is detected against the box's left raycast
        if (leftHit.collider != null)
        {
            //Works because of the layer mask that only the player have access to
            //Meaning if the collider is not null, it must be the player pushing the box

            //ForceMode2D.impulse used to differentiate from default pushing physics
            //Impulse -> One big push instead of gradual pushes
            boxRB.AddForce(Vector2.right * pushForce, ForceMode2D.Impulse);

            Debug.Log("Player pushed on the left side!");
        }
        //Raycast on right side of box
        RaycastHit2D rightHit = Physics2D.Raycast(transform.position, Vector2.right, raycastDistance, pushLayerMask);

        //Move box if player is detected against the box's right raycast
        if (rightHit.collider != null)
        {
            boxRB.AddForce(Vector2.left * pushForce, ForceMode2D.Impulse);

            Debug.Log("Player pushed on the left side!");

        }

        //Dragging logic so boxes don't get stuck on walls
        //Raycast on left side of box
        RaycastHit2D leftDragHit = Physics2D.Raycast(transform.position, Vector2.left, raycastDistance, dragLayerMask);

        //Move box if player is detected against the box's left raycast
        if (leftDragHit.collider != null)
        {
            //ForceMode2D.Force used get the effect of gradual pulls
            //Vector direction of push is inverted, obviously
            boxRB.AddForce(Vector2.left * pushForce, ForceMode2D.Force);

            Debug.Log("Player pulled on the left side!");
        }
        //Raycast on right side of box
        RaycastHit2D rightDragHit = Physics2D.Raycast(transform.position, Vector2.right, raycastDistance, dragLayerMask);

        //Move box if player is detected against the box's right raycast
        if (rightDragHit.collider != null)
        {
            //ForceMode2D.Force used get the effect of gradual pulls
            //Vector direction of push is inverted, obviously
            boxRB.AddForce(Vector2.right * pushForce, ForceMode2D.Force);

            Debug.Log("Player pulled on the right side!");
        }
    }
}
