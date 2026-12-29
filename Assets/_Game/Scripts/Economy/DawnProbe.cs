using System.IO;
using CheckoutAtDawn.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CheckoutAtDawn.Economy
{
    public sealed class DawnProbe : MonoBehaviour
    {
        public static bool Running { get; private set; }

        string stage = "boot";
        float waited;
        int walletBefore;
        int walletAfter;
        int rentPaid;

        void Awake()
        {
            Running = true;
        }

        void OnDestroy()
        {
            Running = false;
        }

        void Update()
        {
            waited += Time.deltaTime;
            var night = NightDirector.Instance;
            if (night == null)
            {
                FailIfLate("night missing");
                return;
            }

            if (stage == "boot")
            {
                var session = RunSession.Ensure();
                session.BeginSolo(false);
                if (night.NightIndex != 1 || night.Wallet == null)
                {
                    SceneManager.LoadScene("Hotel");
                    waited = 0f;
                    return;
                }

                night.PilotStart();
                night.IntroRemainingSkip();
                night.Wallet.Add(120);
                night.Clock.SetElapsed(night.Clock.Duration);
                walletBefore = night.Wallet.Coins;
                stage = "dawn";
                waited = 0f;
                return;
            }

            if (stage == "dawn")
            {
                if (!night.NightOver || night.LastDawn == null)
                {
                    FailIfLate("night did not end");
                    return;
                }

                walletAfter = night.LastDawn.WalletAfter;
                rentPaid = night.LastDawn.Rent;
                var session = RunSession.Ensure();
                if (!night.LastDawn.PaidRent || walletAfter != walletBefore - rentPaid || session.Wallet != walletAfter)
                {
                    Finish("dawn failed: before " + night.LastDawn.WalletBeforeRent + " rent " + rentPaid + " after " + walletAfter + " session " + session.Wallet);
                    return;
                }

                stage = "cards";
                waited = 0f;
                return;
            }

            if (stage == "cards")
            {
                var flow = RunFlow.Instance;
                if (flow == null)
                {
                    FailIfLate("run flow missing");
                    return;
                }

                if (flow.Phase == "dawn" || flow.Phase == "cards")
                {
                    flow.PilotAdvance();
                }

                if (flow.Phase == "shop")
                {
                    stage = "shop";
                    waited = 0f;
                }

                FailIfLate("shop did not open");
                return;
            }

            if (stage == "shop")
            {
                var flow = RunFlow.Instance;
                if (flow != null && flow.Phase == "shop")
                {
                    flow.PilotAdvance();
                }

                stage = "night2";
                waited = 0f;
                return;
            }

            if (stage == "night2")
            {
                var session = RunSession.Ensure();
                if (session.NightIndex < 2 || night.NightIndex < 2 || night.Wallet == null)
                {
                    FailIfLate("night 2 did not start");
                    return;
                }

                if (night.Wallet.Coins != walletAfter || night.Rent != 160)
                {
                    Finish("night 2 wallet wrong: " + night.Wallet.Coins + "/" + night.Rent + " expected " + walletAfter + "/160");
                    return;
                }

                Finish("dawn passed: night 1 " + walletBefore + "/" + rentPaid + " carried " + night.Wallet.Coins + "/" + night.Rent);
            }
        }

        void FailIfLate(string reason)
        {
            if (waited > 8f)
            {
                Finish("dawn failed: " + reason + " stage " + stage);
            }
        }

        void Finish(string line)
        {
            stage = "done";
            Running = false;
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "cad-dawn-result.txt"));
            File.WriteAllText(path, line);
            Debug.Log(line);
        }
    }
}
