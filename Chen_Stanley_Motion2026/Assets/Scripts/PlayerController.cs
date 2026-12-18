using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.Design;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class PlayerController : MonoBehaviour
{
    public Rigidbody2D playerRB;
    public float maxSpeed = 5;
    public float accelerationTime;
    private float acceleration; //acceleration = maxSpeed / accelerationTime

    //deceleration variables
    private float deceleration;
    public float decelerationTime;
    //Facing Direction variable
    //Default facing direction is the first option in the list, which is left in this instance, unless I specify otherwise
    private FacingDirection currentFacingDirection;
    //Raycasting to check for isGrounded
    private float raycastLengthForGroundCheck;//raycast length = playerlength / 2 + small number
    public float playerLength;
    public float raycastSmallNumber;
    public RaycastHit2D groundHit;
    public LayerMask groundLayerMask;
    private Vector2 playerInput;
    //Dashing variables
    public float dashDuration; //The set duration for dashing
    public float timeDashing; //The current time duration of dashing 
    public float dashSpeed; //The distance of dash 
    private bool dashTriggered = false; //Dash logic is triggered after this boolean is set to true
    //If the player is dashing, the player shouldn't be able to walk or anything else
    private bool isDashing = false;

    public enum FacingDirection
    {
        left, right
    }
    public enum MoveState
    {
        idle, move, walk, jump
    }

    private MoveState currentMoveState = MoveState.idle;

    //Jumping variables
    public float apexHeight = 5; //max height of jump
    public float apexTime = 0.5f; //time to get to apexHeight
    public float terminalSpeed = 15; //max falling speed
    private float initialJumpVelocity; //initialJumpVelocity = 2 * apexHeight / apexTime 
    private float gravity;  //gravity = -2 * apexHeight / ((apexTime)^2)
    public bool isJumping;
    public float coyoteTime = 0.5f; //Max time the timer should reset to
    public float coyoteTimer; //The timer that counts down when player is no longer grounded

    //Sprinting Variables
    public float speedClamp;
    public float maxSprintSpeed; //speedClamp = maxSprint speed if isSprinting is true
    public float maxWalkSpeed; //speedClamp = maxWalkSpeed otherwise
    public bool isSprinting;
    public float maxStamina;
    public float currentStamina;
    private float staminaRegainRate = 2f;
    //Rocket Boots variable
    public bool rocketToggle; //Stops the logic for jumping if rocketToggle is true
    public bool isRocketting; //Triggers the movement code
    public float maxRocketFuel;
    public float currentRocketFuel;
    public float fuelRegainRate; // rate of generating rocket fuel
    public float rocketSpeed; 
    // Start is called before the first frame update
    void Start()
    {
        acceleration = maxSpeed / accelerationTime;
        deceleration = maxSpeed / decelerationTime;
        initialJumpVelocity = 2 * apexHeight / apexTime;
        gravity = -2 * apexHeight / (apexTime * apexTime);
        //Player starts with max stamina
        currentStamina = maxStamina;
        currentRocketFuel = maxRocketFuel;
    }

    void FixedUpdate()
    {
        //The input from the player needs to be determined and then passed in the to the MovementUpdate which should
        //manage the actual movement of the character.
        playerInput = new Vector2();

        if (Keyboard.current.rightArrowKey.isPressed)
        {
            playerInput.x += 1f;
        }
        if (Keyboard.current.leftArrowKey.isPressed)
        {
            playerInput.x -= 1f;
        }

        MovementUpdate(playerInput);
    }
    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            dashTriggered = true;
            isDashing = true; 
        }

        //Jump trigger, which happens when spacebar is pressed and player is grounded
        //isJumping cannot be true if rocketToggle is turned on
        if (Keyboard.current.spaceKey.wasPressedThisFrame && coyoteTimer > 0 && rocketToggle == false)
        {
            isJumping = true;
        }

        //debuging
        //Debug.Log("Player's linear velocity" + playerRB.linearVelocity);
        raycastLengthForGroundCheck = playerLength / 2 + raycastSmallNumber;
        Debug.DrawRay(transform.position, Vector2.down * raycastLengthForGroundCheck, Color.red);
        //Debug.Log(IsGrounded());

        //Coyote Time timers and logic 
        if (!IsGrounded())
        {
            coyoteTimer -= Time.deltaTime;
        }
        else
        {
            coyoteTimer = coyoteTime;
        }

        //Sprinting
        if(Keyboard.current.shiftKey.isPressed && currentStamina > 0)
        {
            isSprinting = true;
        }
        else
        {
            isSprinting = false;
        }

        //Stamina logic
        if (Keyboard.current.shiftKey.isPressed)
        {
            if(currentStamina > 0)
            {
                currentStamina -= Time.deltaTime;
            }
        }
        else
        {
            if(currentStamina < maxStamina)
            {
                currentStamina += staminaRegainRate * Time.deltaTime;
            }
        }

        //Rocket Fuel logic // similar to stamina logic
        if(Keyboard.current.spaceKey.isPressed && rocketToggle && currentRocketFuel > 0)
        {
            //Starts a timer that counts down when fuel is being consumed
            isRocketting = true;
            if (currentRocketFuel > 0)
            {
                currentRocketFuel -= Time.deltaTime;
            }
        } 
        else //otherwise, fuel will increase
        {
            isRocketting = false;
            if (currentRocketFuel < maxRocketFuel)
            {
                currentRocketFuel += fuelRegainRate * Time.deltaTime;
            }
        }

        //Trigger rocket mode 
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            if (rocketToggle)
            {
                rocketToggle = false;
            }
            else if (rocketToggle == false)
            {
                rocketToggle = true;
            }
        }

        //Changing layer masks 
        if (Mouse.current.rightButton.isPressed)
        {
            //Change player's layer to DragLayer, which is used by box script to create drag
            gameObject.layer = LayerMask.NameToLayer("DragLayer");
        }
        else if (Mouse.current.leftButton.isPressed)
        {
            gameObject.layer = LayerMask.NameToLayer("PushLayer");
        }
        else
        {
            gameObject.layer = LayerMask.NameToLayer("Default");
        }

    }

    public void MovementUpdate(Vector2 playerInput)
    {
        //Stores the velocity stored inside the player's rigidbody into a new vector3 
        //Player's rigidbody's velocity detects collisions, which is why the vector should--
        //--track the velocity from rigidboy as opposed to the a velocity vector that stores acceleration
        Vector2 currentVelocity = playerRB.linearVelocity;
        if (!isDashing)
        {
            currentVelocity = WalkUpdate(playerInput, currentVelocity);
        }
        else
        {
            if (dashTriggered)
            {
                if(currentFacingDirection  == FacingDirection.left)
                {
                    currentVelocity.x = -dashSpeed;
                }
                else
                {
                    currentVelocity.x = dashSpeed;
                }

                dashTriggered = false;
            }

            timeDashing += Time.deltaTime;
            if(timeDashing > dashDuration)
            {
                isDashing = false;
                timeDashing = 0f;
            }
        }


        //Jumping motion
        //Add initial jump velocity to player's velocity when jump is triggered (by isJumping)

        if(isJumping)
        {
            currentVelocity.y = initialJumpVelocity;
            //Turn isJumping to false when the player becomes grounded and was jumping
            coyoteTimer = 0f;
            isJumping = false;
        }

        //Logic for rocket boots

        if (isRocketting)
        {
            currentVelocity.y += rocketSpeed * Time.fixedDeltaTime;
        }

        //Applying gravity to player velocity when they are airborne 
        if (!IsGrounded() && !isRocketting)
        {
            currentVelocity.y += gravity * Time.fixedDeltaTime;
        }

        //Implementating Terminal falling speed
        if (currentVelocity.y < -terminalSpeed)
        {
            currentVelocity.y = -terminalSpeed;
        }

        //Debug.Log("Vertical velocity" + currentVelocity.y);

        //update player rigid body to movement code 
        //update player rigid body to movement code 
        playerRB.linearVelocity = currentVelocity;

    }

    private Vector2 WalkUpdate(Vector2 playerInput, Vector2 currentVelocity)
    {
        if (playerInput.x != 0)
        {
            //accelerate
            //newVelocity += playerInput.x * Vector2.right * acceleration * Time.deltaTime;
            currentVelocity.x += playerInput.x * acceleration * Time.deltaTime;

        }
        else
        {
            //Decelerate/stop moving 
            ////Deceleration for when going left, where deceleration needs to add to velocity.x to return to 0
            //if (newVelocity.x < 0)
            //{
            //    newVelocity.x += deceleration * Time.deltaTime;
            //}
            ////deceleration for when going right, where deceleration needs to subtract to velocity.x to return to 0
            //else if (newVelocity.x > 0)
            //{
            //    newVelocity.x -= deceleration * Time.deltaTime;

            //New Deceleration logic
            currentVelocity.x = Mathf.MoveTowards(currentVelocity.x, 0, deceleration * Time.deltaTime);
            //We can use Mathf.Sign(newVelocity.x) to do something similiar; not gonna write it down tho (Shown in class)
            //The above method would need a new float variable that stores the change in velocity
            //If the change in velocity is bigger than the velocity, then make the velocity = 0, else, decrease velocity
            //The above float variables would need to be compared in absolute values      

        }

        //The max speed changes depending on if the player is sprinting or not
        if (isSprinting)
        {
            speedClamp = maxSprintSpeed;

        }
        else
        {
            speedClamp = maxWalkSpeed;
        }

        //Maximum speed. Restricts movement to max speed. -maxSpeed is for moving left 
        currentVelocity.x = Mathf.Clamp(currentVelocity.x, -speedClamp, speedClamp);
        //Mathf.Abs + Mathf.Sign can also be used to do the same thing (Shown in class), though it seems inferior

        return currentVelocity;
    }

    public bool IsWalking()
    {
        //if (playerRB.linearVelocity.x == 0)
        //{
        //    return false;
        //}
        //else
        //{
        //    return true;
        //}

        //In-class code that does the above thing, but in one line
        return playerRB.linearVelocity.x != 0;
    }
    public bool IsGrounded()
    {
        //Raycast to check ifGrounded
        groundHit = Physics2D.Raycast(transform.position, Vector2.down, raycastLengthForGroundCheck, groundLayerMask);

        return groundHit.collider != null;
    }

    public FacingDirection GetFacingDirection()
    {
        if(playerRB.linearVelocity.x < 0)
        {
            //The Enum variable will store the facing.left option
            currentFacingDirection = FacingDirection.left;
        } 
        else if(playerRB.linearVelocity.x > 0)
        {
            //The Enum variable will store the facing.right option
            currentFacingDirection = FacingDirection.right;
        }

        //Return the last direction we are facing
        //Will always return something, allowing the method to work
        return currentFacingDirection;
       
    }
}
