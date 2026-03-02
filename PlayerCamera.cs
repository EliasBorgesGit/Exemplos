//|=======================================================================================|
//| Criador:                                                                 Elias Borges |
//| Data de Criação:                                                           17/01/2026 |
//| Data de Última Modificação:                                                02/03/2026 |
//| Sistema Principal:                                                   CÂMERA DO PLAYER |
//| Função do Script:         Script responsável por aplicar a lógica da câmera do player |
//|=======================================================================================|

using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace EB
{
    public class PlayerCamera : MonoBehaviour
    {
#region VARIAVEIS 

        public static PlayerCamera instance;

        [Header("REFERÊNCIAS")]
        public Camera cameraObject;
        public PlayerManager player;
        [SerializeField] Transform cameraPivotTransform;

        [Header("SENSIBILIDADE")]
        [SerializeField] float leftAndRightRotationSpeed = 220f;
        [SerializeField] float upAndDownRotationSpeed = 220f;

        [Header("SUAVIZAÇÃO E PIVOTS")]
        [SerializeField] float cameraSmoothSpeedX = 0.1f;
        [SerializeField] float cameraSmoothSpeedY = 0.1f;
        [SerializeField] float cameraSmoothSpeedZ = 0.1f;
        [SerializeField] float maximumPivot = 60f;
        [SerializeField] float minimumPivot = -60f;

        [Header("LOCK ON - BÁSICO")]
        [SerializeField] float lockOnRadius = 20f;
        [SerializeField] float minimumViewableAngle = -50f;
        [SerializeField] float maximumViewableAngle = 50f;
        [SerializeField] float lockOnTargetFollowSpeed = 0.2f;
        [SerializeField] float unlockedCameraHeight = 1.65f;
        [SerializeField] float lockedCameraHeight = 1.75f;

        [Header("LOCK ON - EFEITOS")] // Colocar valores bem baixos pra ter um resultado melhor
        [SerializeField] float lockOnCameraSmoothSpeedX = 0.05f;
        [SerializeField] float lockOnCameraSmoothSpeedY = 0.05f;
        [SerializeField] float lockOnCameraSmoothSpeedZ = 0.05f;
        [SerializeField] float setCameraHeightSpeed = 0.025f;
        [SerializeField] float unlockCameraHeightSpeed = 0.1f;

        [Header("LOCK ON - MOUSE")]
        public float mouseLockOnSensitivity = 4f;
        public float lockOnSwitchCooldown = 10f;
        [HideInInspector] public float currentLockOnSwitchTimer = 0f;

        [Header("COLISÃO")]
        [SerializeField] float cameraCollisionRadius = 0.05f;
        [SerializeField] float cameraCollisionTime = 0.2f;
        [SerializeField] LayerMask collideWithLayers;

        [Header("VALORES DE CÂMERA (APENAS PARA VISUALIZAÇÃO)")]
        [SerializeField] float leftAndRightLookAngle;
        [SerializeField] float upAndDownLookAngle;

        [Header("LOCK CURSOR - DEBUG")]
        [SerializeField] bool lockCursor = false;

        // Vector3
        private Vector3 cameraVelocity;
        private Vector3 cameraObjectPosition;
        private Vector3 setCameraHeightVelocity = Vector3.zero;

        // Floats
        private float cameraZPosition;
        private float targetCameraZPosition;
        private float defaultSmoothSpeedX;
        private float defaultSmoothSpeedY;
        private float defaultSmoothSpeedZ;

        // Coroutines
        private Coroutine cameraLockOnHeightCoroutine;

        // Outros Códigos
        private List<CharacterManager> availableTargets = new List<CharacterManager>();
        [HideInInspector] public CharacterManager nearestLockOnTarget;
        [HideInInspector] public CharacterManager leftLockOnTarget;
        [HideInInspector] public CharacterManager rightLockOnTarget;

#endregion

#region FUNCOES BASE

        private void Awake()
        {
                if(instance == null)
                {
                    instance = this;
                }
                else
                {
                    Destroy(gameObject);
                }
        }

        private void Start()
        {
                DontDestroyOnLoad(gameObject);
                cameraZPosition = cameraObject.transform.localPosition.z;

                defaultSmoothSpeedX = cameraSmoothSpeedX;
                defaultSmoothSpeedY = cameraSmoothSpeedY;
                defaultSmoothSpeedZ = cameraSmoothSpeedZ;
        }

#endregion

#region CONTROLE DE CAMERA

        // Controla todas as outras funções de câmera e é chamada no player manager
        public void HandleAllCameraActions()
        {
                if(player != null)
                {
                    HandleOnLockOnSmoothSpeedValues();
                    HandleFollowTarget();
                    HandleLockOnVisual();
                    HandleRotations();
                    HandleCollisions();
                    LockCursor();
                }

        }

        // Controla a parte visual do LockOn, tanto o canvas quanto a imagem lá de dentro do alvo (****atualizar pra usar o combat manager)
        private void HandleLockOnVisual()
        {
                if (player.playerNetworkManager.isLockedOn.Value && player.playerCombatManager.currentTarget != null)
                {
                    PlayerUIManager.instance.lockOnVisual.SetActive(true);

                    Vector3 targetPos = player.playerCombatManager.currentTarget.characterCombatManager.lockOnTransform.position;
                    PlayerUIManager.instance.lockOnVisual.transform.position = targetPos;
                    PlayerUIManager.instance.lockOnVisual.transform.rotation = cameraObject.transform.rotation;

                    float distance = Vector3.Distance(cameraObject.transform.position, targetPos);
                    float scaleValue = (distance * 0.02f) + 0.1f;
                    scaleValue = Mathf.Clamp(scaleValue, 0.1f, 0.5f); 

                    PlayerUIManager.instance.lockOnVisual.transform.localScale = Vector3.one * scaleValue;
                }
                else
                {
                    if (PlayerUIManager.instance.lockOnVisual.activeInHierarchy)
                    {
                        PlayerUIManager.instance.lockOnVisual.SetActive(false);
                    }
                }
        }

        // Controla a velocidade que a câmera segue o player no lockon
        private void HandleOnLockOnSmoothSpeedValues()
        {
                if (player.playerNetworkManager.isLockedOn.Value)
                {
                    cameraSmoothSpeedX = lockOnCameraSmoothSpeedX;
                    cameraSmoothSpeedY = lockOnCameraSmoothSpeedY;
                    cameraSmoothSpeedZ = lockOnCameraSmoothSpeedZ;
                }
                else
                {
                    cameraSmoothSpeedX = defaultSmoothSpeedX;
                    cameraSmoothSpeedY = defaultSmoothSpeedY;
                    cameraSmoothSpeedZ = defaultSmoothSpeedZ;
                }
        }

        // Controla a parte de seguir o player (*** Colocar SmoothDamp pros eixos pra não flickar)
        private void HandleFollowTarget()
        {
                Vector3 targetPosition = player.transform.position;
                Vector3 newPosition = Vector3.zero;

                // SmoothDamp pro Eixo X
                newPosition.x = Mathf.SmoothDamp(transform.position.x, targetPosition.x, ref cameraVelocity.x, cameraSmoothSpeedX);
                
                // SmoothDamp pro Eixo Y
                newPosition.y = Mathf.SmoothDamp(transform.position.y, targetPosition.y, ref cameraVelocity.y, cameraSmoothSpeedY);
                
                // SmoothDamp pro Eixo Z
                newPosition.z = Mathf.SmoothDamp(transform.position.z, targetPosition.z, ref cameraVelocity.z, cameraSmoothSpeedZ);

                transform.position = newPosition;
        }

            // Controla a rotação da câmera com o controle e o mouse
            private void HandleRotations()
            {
                if(player.playerNetworkManager.isLockedOn.Value)
                {
                    // ROTAÇÃO DO OBJETO PAI
                    Vector3 rotationDirection = player.playerCombatManager.currentTarget.characterCombatManager.lockOnTransform.position - transform.position;
                    rotationDirection.Normalize();
                    rotationDirection.y = 0;

                    Quaternion targetRotation = Quaternion.LookRotation(rotationDirection);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, lockOnTargetFollowSpeed);

                    // ROTAÇÃO DO PIVOT
                    rotationDirection = player.playerCombatManager.currentTarget.characterCombatManager.lockOnTransform.position - cameraPivotTransform.position;
                    rotationDirection.Normalize();

                    targetRotation = Quaternion.LookRotation(rotationDirection);
                    cameraPivotTransform.transform.rotation = Quaternion.Slerp(cameraPivotTransform.rotation, targetRotation, lockOnTargetFollowSpeed);
                    
                    leftAndRightLookAngle = transform.eulerAngles.y;
                    upAndDownLookAngle = cameraPivotTransform.localEulerAngles.x;

                    // NORMALIZAÇÃO: Se o ângulo for maior que 180 converte para negativo
                    if (upAndDownLookAngle > 180)
                    {
                        upAndDownLookAngle -= 360;
                    }
                }
                else
                {
                    // CONTROLE MANUAL (MOUSE / ANALÓGICO)
                    float horizontalInput = PlayerInputManager.instance.cameraHorizontal_Input;
                    float verticalInput = PlayerInputManager.instance.cameraVertical_Input;

                    leftAndRightLookAngle += (horizontalInput * leftAndRightRotationSpeed) * Time.deltaTime;
                    upAndDownLookAngle -= (verticalInput * upAndDownRotationSpeed) * Time.deltaTime;

                    upAndDownLookAngle = Mathf.Clamp(upAndDownLookAngle, minimumPivot, maximumPivot);

                    Vector3 cameraRotation = Vector3.zero;
                    Quaternion targetRotation;

                    cameraRotation.y = leftAndRightLookAngle;
                    targetRotation = Quaternion.Euler(cameraRotation);
                    transform.rotation = targetRotation;

                    cameraRotation = Vector3.zero;
                    cameraRotation.x = upAndDownLookAngle;
                    targetRotation = Quaternion.Euler(cameraRotation);
                    cameraPivotTransform.localRotation = targetRotation;
                }
            }

        // Controla as colisões da câmera com o cenário
        private void HandleCollisions()
        {
                    targetCameraZPosition = cameraZPosition;
                    RaycastHit hit;
                    Vector3 direction = cameraObject.transform.position - cameraPivotTransform.position;
                    direction.Normalize();

                    if(Physics.SphereCast(cameraPivotTransform.position, cameraCollisionRadius, direction, out hit, Mathf.Abs(targetCameraZPosition), collideWithLayers))
                    {
                        float distanceFromHitObject = Vector3.Distance(cameraPivotTransform.position, hit.point);
                        targetCameraZPosition = -(distanceFromHitObject - cameraCollisionRadius);
                    }

                    if(Mathf.Abs(targetCameraZPosition) < cameraCollisionRadius)
                    {
                        targetCameraZPosition = -cameraCollisionRadius;
                    }

                    cameraObjectPosition.z = Mathf.Lerp(cameraObject.transform.localPosition.z, targetCameraZPosition, cameraCollisionTime);
                    cameraObject.transform.localPosition = cameraObjectPosition;
        }

        // Controla a parte de verificar os alvos pro lock on
        public void HandleLocatingLockOnTargets()
        {
                float shortestDistance = Mathf.Infinity;
                float shortestDistanceOfRightTarget = Mathf.Infinity;
                float shortestDistanceOfLeftTarget = -Mathf.Infinity;

                Collider[] colliders = Physics.OverlapSphere(player.transform.position, lockOnRadius, WorldUtilityManager.instance.GetCharacterLayers());

                for (int i = 0; i < colliders.Length; i++)
                {
                    CharacterManager lockOnTarget = colliders[i].GetComponent<CharacterManager>();

                    if (lockOnTarget != null)
                    {
                        Vector3 lockOnTargetsDirection = lockOnTarget.transform.position - player.transform.position;
                        float distanceFromTarget = Vector3.Distance(player.transform.position, lockOnTarget.transform.position);
                        float viewableAngle = Vector3.Angle(lockOnTargetsDirection, cameraObject.transform.forward);

                        // Se tiver morto ignora e vai pro próximo
                        if(lockOnTarget.isDead.Value) continue;

                        // Importante fazer isso, pra caso o alvo seja o player, ele procurar por outro
                        if(lockOnTarget.transform.root == player.transform.root) continue;

                        if(viewableAngle > minimumViewableAngle && viewableAngle < maximumViewableAngle)
                        {
                            RaycastHit hit;

                            if(Physics.Linecast(player.playerCombatManager.lockOnTransform.position, 
                            lockOnTarget.characterCombatManager.lockOnTransform.position, 
                            out hit, WorldUtilityManager.instance.GetEnviroLayers()))
                            {
                                continue;
                            }
                            else
                            {
                                availableTargets.Add(lockOnTarget);
                            }
                        }
                    }
                }

                for (int k = 0; k < availableTargets.Count; k++)
                {
                    if (availableTargets[k] != null)
                    {
                        float distanceFromTarget = Vector3.Distance(player.transform.position, availableTargets[k].transform.position);

                        if (distanceFromTarget < shortestDistance)
                        {
                            shortestDistance = distanceFromTarget;
                            nearestLockOnTarget = availableTargets[k];
                        }

                        if (player.playerNetworkManager.isLockedOn.Value)
                        {
                            Vector3 relativeEnemyPosition = player.transform.InverseTransformPoint(availableTargets[k].transform.position);

                            var distanceFromLeftTarget = relativeEnemyPosition.x;
                            var distanceFromRightTarget = relativeEnemyPosition.x;

                            if (availableTargets[k] == player.playerCombatManager.currentTarget)
                                continue;

                            if (relativeEnemyPosition.x <= 0.00 && distanceFromLeftTarget > shortestDistanceOfLeftTarget)
                            {
                                shortestDistanceOfLeftTarget = distanceFromLeftTarget;
                                leftLockOnTarget = availableTargets[k];
                            }

                            else if (relativeEnemyPosition.x >= 0.00 && distanceFromRightTarget < shortestDistanceOfRightTarget)
                            {
                                shortestDistanceOfRightTarget = distanceFromRightTarget;
                                rightLockOnTarget = availableTargets[k];
                            }
                        }
                    }
                    else
                    {
                        ClearLockOnTargets();
                        player.playerNetworkManager.isLockedOn.Value = false;
                    }
                }
        }

        // Controla a coroutine da altura da câmera
        public void SetLockCameraHeight()
        {
            if(cameraLockOnHeightCoroutine != null)
            {
                StopCoroutine(cameraLockOnHeightCoroutine);
            }

            cameraLockOnHeightCoroutine = StartCoroutine(SetCameraHeight());
        }

        // Controla o ato de remover os alvos do lockon
        public void ClearLockOnTargets()
        {
            nearestLockOnTarget = null;
            leftLockOnTarget = null;
            rightLockOnTarget = null;
            availableTargets.Clear();
        }

#endregion

#region IEnumerators

        // Controla a lógica de definir um alvo na hora do input de lock on
        public IEnumerator WaitThenFindNewTarget()
        {
            while(player.isPerformingAction)
            {
                yield return null;
            }

            ClearLockOnTargets();
            HandleLocatingLockOnTargets();

            if(nearestLockOnTarget != null)
            {
                player.playerCombatManager.SetTarget(nearestLockOnTarget);
                player.playerNetworkManager.isLockedOn.Value = true;
            }

            yield return null;
        }

        // Controla a altura da câmera em relação ao lockOn
        private IEnumerator SetCameraHeight()
        {
            float duration = 1;
            float timer = 0;

            Vector3 newLockedCameraHeight = new Vector3(cameraPivotTransform.transform.localPosition.x, lockedCameraHeight);
            Vector3 newUnLockedCameraHeight = new Vector3(cameraPivotTransform.transform.localPosition.x, unlockedCameraHeight);

                while (timer < duration)
                {
                    timer += Time.deltaTime;

                    if (player != null)
                    {
                        if (player.playerCombatManager.currentTarget != null)
                        {                        
                            cameraPivotTransform.transform.localPosition =
                            Vector3.SmoothDamp(cameraPivotTransform.transform.localPosition, newLockedCameraHeight, ref setCameraHeightVelocity, setCameraHeightSpeed);
                        }
                        else
                        {
                            cameraPivotTransform.transform.localPosition =
                            Vector3.SmoothDamp(cameraPivotTransform.transform.localPosition, newUnLockedCameraHeight, ref setCameraHeightVelocity, unlockCameraHeightSpeed);
                        }
                    }
                    yield return null;
                }

                if (player != null)
                {
                    if (player.playerCombatManager.currentTarget != null)
                    {
                        cameraPivotTransform.transform.localPosition = newLockedCameraHeight;
                    }
                    else
                    {
                        cameraPivotTransform.transform.localPosition = newUnLockedCameraHeight;
                    }
                }
                yield return null;
            }

#endregion

#region DEBUG

        // Controla o Cursor no centro da tela e deixa ele invisível
        private void LockCursor()
        {
            if(!player.IsOwner) return;

            if(lockCursor == true)
            {
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }
            else
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
        }

#endregion
    
    }

}
