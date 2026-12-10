using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;


namespace Wendogo
{
    public class ServerManager : NetworkBehaviour
    {
        #region Variables

        public static ServerManager Instance { get; private set; }

        public event Action<ulong, ulong> OnTargetSelected;

        public string menuSceneName = "Menu";
        public string gameSceneName = "Game";

        public Dictionary<ulong, PlayerController> PlayersById { get; private set; }
        public static Dictionary<ulong, string> GlobalPlayersByName { get; private set; } = new();

        public int playerHealthAsked;

        public int playerFoodAsked;

        public int playerWoodAsked;

        #endregion

        #region Action

        public event Action OnAssignedRoles;
        public event Action OnDrawCard;
        public event Action<ulong> OnPlayerTurnEnded;
        public event Action OnResolveCardNightConsequences;
        public event Action OnCheckTriggerVote;
        public event Action OnAnimationFinished;

        #endregion

        #region Network Variables

        public NetworkVariable<int> PlayerReadyCount = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public NetworkVariable<int> PlayerFinishSceneLoadedCpt = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public NetworkList<int> Votes = new(
            new List<int>(),
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public NetworkVariable<Cycle> currentCycle = new(
            Cycle.Day,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public NetworkList<PlayerAction> nightActions = new(
            new List<PlayerAction>(),
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public NetworkVariable<int> currentTurn = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public NetworkVariable<int> _foodInRitual = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public NetworkVariable<int> _woodInRitual = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public NetworkVariable<int> endGameAnimationFinishedCpt = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public NetworkVariable<int> livingPlayerCount = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public NetworkList<ulong> DeadPlayersId = new(
            new List<ulong>(),
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        #endregion

        #region Basic Method

        // Called during script initialization to configure the ServerManager instance
        // and disable certain objects for clients (non-server).
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        // Initializes the dictionary of players present in the scene,
        // mapping their network ID to their corresponding PlayerController.
        // Also registers each player in the GameStateMachine.
        public void InitializePlayers()
        {
            if (!IsServer) return;
            
            PlayerFinishSceneLoadedCpt.Value = 0;
            PlayersById = FindObjectsByType<PlayerController>(FindObjectsSortMode.None).ToDictionary(p => p.OwnerClientId);
            UpdateLivingPlayerCount();

            foreach (var player in PlayersById.Values)
            {
                GameStateMachine.Instance.RegisterPlayerID(player.OwnerClientId);
            }

            GameStateMachine.Instance.OnTurnChanged += newTurn => currentTurn.Value = newTurn;
            GameStateMachine.Instance.OnCycleChanged += newCycle => currentCycle.Value = newCycle;

            GameStateMachine.Instance.ForceInitialSync();
        }

        // Starts loading the game scene from the server if it's not already active.
        public void LaunchGame()
        {
            if (IsServer && SceneManager.GetActiveScene().name != gameSceneName)
                NetworkManager.SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
        }
        // When the game is over, go back to the menu scene
        public void ReturnToMenu()
        {
            if (IsServer) NetworkManager.SceneManager.LoadScene(menuSceneName, LoadSceneMode.Single);
        }

        public string GetPlayerName(ulong clientId)
        {
            return GlobalPlayersByName.GetValueOrDefault(clientId, "Unknown Player");
        }

        public List<PlayerController> GetAllPlayers()
        {
            // Récupère tous les PlayerController sans tri (plus rapide)
            PlayerController[] foundPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            return new List<PlayerController>(foundPlayers);
        }

        public void ResetEndGameAnimationFinishedCpt()
        {
            endGameAnimationFinishedCpt.Value = 0;
        }
        
        private void UpdateLivingPlayerCount()
        {
            int count = PlayersById.Values.Count(p => !DeadPlayersId.Contains(p.OwnerClientId));
            livingPlayerCount.Value = count;
        }

        #endregion

        #region RPC

        [Rpc(SendTo.Server)]
        public void RemovePlayerFromListsRpc(ulong playerId)
        {
            PlayersById.Remove(playerId);
            DeadPlayersId.Add(playerId);
            UpdateLivingPlayerCount();
            GameStateMachine.Instance.UnregisterPlayerID(playerId);
        }

        // Assigns roles to players based on their network IDs. Called from the server.
        // Each player receives their role via a ClientRpc.
        [Rpc(SendTo.Server)]
        public void AssignRolesToPlayersRpc(ulong[] clientIds, RoleType[] roles)
        {
            for (int i = 0; i < clientIds.Length; i++)
            {
                ulong id = clientIds[i];
                RoleType role = roles[i];

                if (PlayersById.TryGetValue(id, out var player))
                {
                    player.GetRoleRpc(role, RpcTarget.Single(id, RpcTargetUse.Temp));
                }
            }

            OnAssignedRoles?.Invoke();
        }

        // Sends drawn cards to each player from the server.
        // Each player receives their cards via a ClientRpc.
        [Rpc(SendTo.Server)]
        public void SendCardsToPlayersRpc(ulong[] target, int[][] intArray)
        {
            for (int i = 0; i < target.Length; i++)
            {
                ulong id = target[i];
                int[] cards = intArray[i];

                if (PlayersById.TryGetValue(id, out var player))
                {
                    player.GetCardsRpc(cards, RpcTarget.Single(id, RpcTargetUse.Temp));
                }
            }
            OnDrawCard?.Invoke();
        }

        // Starts the turn of the specified player by calling a ClientRpc on the client side.
        [Rpc(SendTo.Server)]
        public void PlayerTurnRpc(ulong playerId)
        {
            if (PlayersById.TryGetValue(playerId, out var player))
            {
                player.StartMyTurnRpc(RpcTarget.Single(playerId, RpcTargetUse.Temp));
            }
        }

        // Notifies that a player's turn has ended by invoking the corresponding event.
        [Rpc(SendTo.Server)]
        public void PlayerTurnEndedRpc(ulong playerId)
        {
            OnPlayerTurnEnded?.Invoke(playerId);
        }

        // Asks the server to draw cards for a specific player from a specific deck via the GameStateMachine.
        // Used when cards are missing (e.g., after usage).
        [Rpc(SendTo.Server)]
        public void TransmitMissingCardsRpc(int drawXCardsFromDeck, int deckID, RpcParams rpcParams = default)
        {
            ulong idClientAppelant = rpcParams.Receive.SenderClientId;
            GameStateMachine.Instance.DrawCards(idClientAppelant, deckID, drawXCardsFromDeck);
        }

        [Rpc(SendTo.Server)]
        public void TransmitPlayedCardRpc(int cardID, ulong target, int nbFood, int nbWood, RpcParams rpcParams = default)
        {
            ulong origin = rpcParams.Receive.SenderClientId;
            GameStateMachine.Instance.CheckCardPlayed(cardID, origin, target, nbFood, nbWood);
        }

        [Rpc(SendTo.Server)]
        public void TryApplyPassiveRpc(int playedCardId, ulong origin, ulong target)
        {
            if (PlayersById.TryGetValue(target, out var player))
                player.TryApplyPassiveRpc(playedCardId, origin, RpcTarget.Single(target, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        public void ApplyBuildRitualRpc(int playedCardID, ulong origin, int nbFood, int nbWood)
        {
            if (PlayersById.TryGetValue(origin, out var player))
                player.ApplyBuildRitualRpc(playedCardID, origin, nbFood, nbWood, RpcTarget.Single(origin, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        public void FinishedPassiveCardPlayedRpc(int cardId, ulong origin, bool isHiddenPassiveCards)
        {
            if (PlayersById.TryGetValue(origin, out var player))
            {
                if (isHiddenPassiveCards)
                    player.AddHiddenPassiveCardRpc(cardId, RpcTarget.Single(origin, RpcTargetUse.Temp));
                else
                    player.AddPassiveCardRpc(cardId, RpcTarget.Single(origin, RpcTargetUse.Temp));

                player.FinishedCardPlayedRpc(RpcTarget.Single(origin, RpcTargetUse.Temp));
            }
        }

        [Rpc(SendTo.Server)]
        public void SynchronizePlayerValuesRpc(bool copyToHidden)
        {
            foreach (var player in PlayersById.Values)
            {
                if (copyToHidden)
                    player.CopyPublicToHiddenRpc(RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
                else
                    player.CopyHiddenToPublicRpc(RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
            }
        }

        [Rpc(SendTo.Server)]
        public void AskToDestructTrapsRpc()
        {
            foreach (var playerId in PlayersById)
            {
                var id = playerId.Key;
                if (PlayersById.TryGetValue(id, out var player))
                {
                    player.DestructAllTrapsRpc(RpcTarget.Single(id, RpcTargetUse.Temp));
                }
            }
        }

        [Rpc(SendTo.Server)]
        public void IncrementPlayerFinishedLoadCountRpc()
        {
            PlayerFinishSceneLoadedCpt.Value++;

                if (!AutoSessionBootstrapper.AutoConnect)
                {
                    if (PlayerFinishSceneLoadedCpt.Value >= NetworkManager.Singleton.ConnectedClientsList.Count)
                    {
                        Debug.Log("All Players are here.");
                        
                        // Debug de GlobalPlayersByName
                        Debug.Log("==== GlobalPlayersByName contents ====");
                        foreach (var kvp in GlobalPlayersByName)
                        {
                            Debug.Log($"ClientId: {kvp.Key} | Name: {kvp.Value}");
                        }
                        Debug.Log("======================================");

                        // Envoie une requête d'UI update à tout le monde
                        foreach (var player in PlayersById.Values)
                        {
                            player.SetupLocalUIRpc(RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
                        }

                        GameStateMachine.Instance.StartStateMachine();
                    }
                    else
                    {
                        Debug.Log("Waiting for all players to load the scene");
                    }
                }
        }

        [Rpc(SendTo.Server)]
        public void IncrementEndGameAnimationFinishedCptRpc()
        {
            endGameAnimationFinishedCpt.Value++;
            if (endGameAnimationFinishedCpt.Value >= PlayersById.Count)
                OnAnimationFinished?.Invoke();
        }

        [Rpc(SendTo.Server)]
        public void UseAllUIForVotersRpc(bool setUIActive, bool activePlayerInput)
        {
            foreach (var player in PlayersById.Values)
                player.UseVoteUIRpc(setUIActive, activePlayerInput, RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
            
            // Handle the case where the player is dead
            foreach (var deadPlayerId in DeadPlayersId)
            {
                var deadPlayer = PlayerController.GetDeadPlayer(deadPlayerId);
                if (deadPlayer != null) deadPlayer.DisablePrefabIfActiveRpc(RpcTarget.Single(deadPlayerId, RpcTargetUse.Temp));;
            }
        }

        [Rpc(SendTo.Server)]
        public void RegisterPlayerNameRpc(ulong clientId, string playerName)
        {
            // Adding a new user
            GlobalPlayersByName[clientId] = playerName;
        
            // Inform all customers of the network-side change (RPC)
            UpdateGlobalNameListClientRpc(clientId, playerName);
        }

        [Rpc(SendTo.Server)]
        public void UnregisterPlayerNameRpc(ulong clientId)
        {
            if (IsServer && GlobalPlayersByName.ContainsKey(clientId))
            {
                GlobalPlayersByName.Remove(clientId);

                // Inform all customers of the network-side change (RPC)
                //UpdateGlobalNameListClientRpc(clientId, null);
            }
        }

        [Rpc(SendTo.Everyone)]
        private void UpdateGlobalNameListClientRpc(ulong clientId, string playerName)
        {
            if (playerName != null)
            {
                // Adding or updating the client-side name
                GlobalPlayersByName[clientId] = playerName;
            }
            else
            {
                // Client-side player removal
                if (GlobalPlayersByName.ContainsKey(clientId))
                    GlobalPlayersByName.Remove(clientId);
            }
        }

        [Rpc(SendTo.Server)]
        public void GetPlayerFoodRpc(ulong clientID)
        {
            var player = PlayerController.GetPlayer(clientID);
            playerFoodAsked = player.food.Value;
        }

        [Rpc(SendTo.Server)]
        public void GetPlayerWoodRpc(ulong clientID)
        {
            var player = PlayerController.GetPlayer(clientID);
            playerWoodAsked = player.wood.Value;
        }

        [Rpc(SendTo.Server)]
        public void GetPlayerHealthRpc(ulong clientID)
        {
            var player = PlayerController.GetPlayer(clientID);
            playerHealthAsked = player.health.Value;
        }

        [Rpc(SendTo.Server)]
        public void AddRessourceToRitualRpc(bool isHiddenList, bool isFood, bool isRealResource, int value)
        {
            var resourceType = isFood ? ResourceType.Food : ResourceType.Wood;
            GameStateMachine.Instance.AddRessourceToRitual(isHiddenList, resourceType, isRealResource, value);
        }

        [Rpc(SendTo.Server)]
        public void CheckPlayerHealthRpc()
        {
            foreach (var player in PlayersById.Values)
                player.CheckPlayerHealthRpc(RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        public void FinishedPlayGroupCardRpc()
        {
            OnResolveCardNightConsequences?.Invoke();
        }

        [Rpc(SendTo.Server)]
        public void FinishedVotingStateRpc()
        {
            OnCheckTriggerVote?.Invoke();
        }

        [Rpc(SendTo.Server)]
        public void SendVoteRpc(int chosenTarget)
        {
            PlayerReadyCount.Value++;
            Votes.Add(chosenTarget);
            Debug.Log($"Vote done with {chosenTarget} and player ready count at {PlayerReadyCount.Value}");
        }

        [Rpc(SendTo.Server)]
        public void ClearVoteRpc()
        {
            Debug.LogWarning("Votes Cleared");
            Votes.Clear();
            PlayerReadyCount.Value = 0;
        }

        [Rpc(SendTo.Server)]
        public void ChangePlayerHealthRpc(int damage, ulong playerId)
        {
            var player = PlayerController.GetPlayer(playerId);
            player.RequestHealthChangeRpc(damage, RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        public void ChangePlayerResourceRpc(int resourceType, int amount, ulong playerId)
        {
            var player = PlayerController.GetPlayer(playerId);
            player.RequestResourceChangeRpc(resourceType, amount, RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Everyone)]
        public void AskToUnlockResourcesRpc(bool isFood, bool isBlock)
        {
            GameStateMachine.Instance.AskToUnlockResources(isFood, isBlock);
        }

        [Rpc(SendTo.Server)]
        public void RevealCardsRpc(ulong[] playerIDs, int[][] arrayCardsID)
        {
            for (int i = 0; i < playerIDs.Length; i++)
            {
                var player = PlayerController.GetPlayer(playerIDs[i]);
                if (player == null) continue;

                if (playerIDs[i] == player.LocalPlayerId)
                    continue;

                var cards = arrayCardsID[i];
                if (cards == null) continue;

                player.ShowCardsDivinationRpc(cards, RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
            }
        }

        [Rpc(SendTo.Server)]
        public void MuteAllPlayersRpc(bool mute)
        {
            foreach (var player in PlayersById.Values)
                player.MuteRpc(mute, RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        public void MutePlayerRpc(bool mute, ulong playerId)
        {
            if (PlayersById.TryGetValue(playerId, out var player))
                player.MuteRpc(mute, RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        public void GroupSelectTargetAsyncForAllPlayersRpc()
        {
            foreach (var player in PlayersById.Values)
                player.GroupSelectTargetAsyncRpc(RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
        }
        //
        // [Rpc(SendTo.Server)]
        // public void EnableInputAndDisableMovingCardsRpc()
        // {
        //     foreach (var player in PlayersById.Values)
        //         player.EnableInputAndDisableMovingCardsRpc(RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
        // }

        [Rpc(SendTo.Server)]
        public void ShowCardsCanvaRpc(int CardId, ulong clientID)
        {
            var player = PlayerController.GetPlayer(clientID);
            player.ShowCardsCanvaRpc(CardId, RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        public void DeleteCardsAllPlayersRpc(string cardName)
        {
            foreach (var player in PlayersById.Values)
                player.DeleteCardFromZoneRpc(cardName, RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
        }
        
        [Rpc(SendTo.Server)]
        public void AskChangeGuardianStatusRpc(bool isGuardian, ulong clientID, int designatedGuardianID = -1)
        {
            var player = PlayerController.GetPlayer(clientID);
            player.ChangeGuardianStatusRpc(isGuardian, designatedGuardianID, RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        public void SetPlayerTurnStateRpc(bool isPlayerTurn, ulong clientID)
        {
            if (PlayersById.TryGetValue(clientID, out var player))
                player.SetPlayerTurnStateRpc(isPlayerTurn, RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
        }


        [Rpc(SendTo.Server)]
        public void SetStealingAllPlayersRpc(int id)
        {
            foreach (var player in PlayersById.Values)
                player.SetStolenIDRpc(id, RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
        }
        
        

        [Rpc(SendTo.Server)]
        public void DrawMissingCardRpc(ulong id, int deck, int amount)
        {
            GameStateMachine.Instance.DrawCards(id, deck, amount);
        }

        #endregion

        #region RPC Animation

        [Rpc(SendTo.Everyone)]
        public void BroadcastSharedFXEventRpc(FXEventContext fxEventContext)
        {
            GameEvents.RaiseLocalFX(fxEventContext);
        }

        [Rpc(SendTo.Server)]
        public void BroadcastLocalFXEventToPlayerRpc(FXEventContext fxEventContext)
        {
            if (PlayersById.TryGetValue(fxEventContext.playerID, out var player))
                player.BroadcastLocalFXEventToPlayerRpc(fxEventContext, RpcTarget.Single(fxEventContext.playerID, RpcTargetUse.Temp));

            if (DeadPlayersId.Contains(fxEventContext.playerID))
            {
                var playerController = PlayerController.GetDeadPlayer(fxEventContext.playerID);
                if (playerController.isDead.Value)
                    playerController.BroadcastLocalFXEventToPlayerRpc(fxEventContext, RpcTarget.Single(fxEventContext.playerID, RpcTargetUse.Temp));
            }
        }
        
        /* ---------------------------------------------------- */
        
        [Rpc(SendTo.Server)]
        public void BroadcastSharedFXEventExcludingPlayerRpc(FXEventContext fxEventContext)
        {
            ulong excludePlayerId = fxEventContext.playerID;
            
            foreach (var player in PlayersById)
            {
                if (player.Key != excludePlayerId)
                {
                    var playerController = player.Value;
                    playerController.BroadcastLocalFXEventToPlayerRpc(fxEventContext, RpcTarget.Single(player.Key, RpcTargetUse.Temp));;
                }
            }

            foreach (var deadPlayerId in DeadPlayersId)
            {
                if (deadPlayerId != excludePlayerId)
                {
                    var deadPlayerController = PlayerController.GetDeadPlayer(deadPlayerId);
                    if (deadPlayerController != null && deadPlayerController.isDead.Value)
                    {
                        deadPlayerController.BroadcastLocalFXEventToPlayerRpc(fxEventContext, RpcTarget.Single(deadPlayerId, RpcTargetUse.Temp));
                    }
                }
            }
        }

        [Rpc(SendTo.Server)]
        public void BroadcastLocalFXEventToPlayerButTargetOtherRpc(FXEventContext fxEventContext, ulong targetPlayer)
        {
            if (PlayersById.TryGetValue(targetPlayer, out var player))
                player.BroadcastLocalFXEventToPlayerRpc(fxEventContext, RpcTarget.Single(targetPlayer, RpcTargetUse.Temp));

            if (DeadPlayersId.Contains(targetPlayer))
            {
                var playerController = PlayerController.GetDeadPlayer(targetPlayer);
                if (playerController.isDead.Value)
                    playerController.BroadcastLocalFXEventToPlayerRpc(fxEventContext, RpcTarget.Single(targetPlayer, RpcTargetUse.Temp));
            }
        }
        
        #endregion
    }
}
