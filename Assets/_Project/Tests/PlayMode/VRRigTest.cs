using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;

namespace EduGallery.Tests
{
    /// <summary>
    /// The VR rig without a headset: it starts without errors, it has controllers and hands, and a hand can use the
    /// objects of the game. What it cannot check (tracking, gestures, comfort) has to be tried on the Quest.
    /// </summary>
    public class VRRigTest
    {
        [SetUp]
        public void UseTemporarySaveFolder() => TestData.UseTemporaryFolder();

        [TearDown]
        public void RemoveTemporarySaveFolder()
        {
            Time.timeScale = 1f;
            TestData.RemoveTemporaryFolder();
        }

        [UnityTest]
        public IEnumerator Hands_PressTakeAndPause_LikeTheControllers()
        {
            SceneManager.LoadScene("Museum");
            yield return null;
            VRPlayer rig = Object.FindObjectsByType<VRPlayer>(FindObjectsInactive.Include).Single();
            PlayerRig.Current.gameObject.SetActive(false);
            rig.gameObject.SetActive(true);
            yield return null;
            yield return null;
            Assert.AreEqual(rig, PlayerRig.Current, "The VR rig is the player.");
            Assert.IsNotNull(rig.GetComponentInChildren<TunnelingVignetteController>(true), "The comfort vignette is there.");

            var modality = rig.GetComponent<XRInputModalityManager>();
            foreach (GameObject hand in new[] { modality.leftController, modality.rightController, modality.leftHand, modality.rightHand })
            {
                Assert.IsNotNull(hand, "The rig has two controllers and two hands.");
                Assert.IsNotNull(hand.GetComponentInChildren<NearFarInteractor>(true), $"{hand.name} can point and take.");
            }

            // No device is connected: the test switches the right hand on, as the toolkit does when it sees a hand.
            modality.enabled = false;
            modality.rightHand.SetActive(true);
            yield return null;
            IXRSelectInteractor pinch = modality.rightHand.GetComponentInChildren<NearFarInteractor>(true);
            XRInteractionManager manager = Object.FindAnyObjectByType<XRInteractionManager>();

            // Take the key of the tutorial, and let it go.
            Grabbable key = Object.FindObjectsByType<Grabbable>().First(g => g.id == "key");
            IXRSelectInteractable keyTarget = key.GetComponent<XRGrabInteractable>();
            manager.SelectEnter(pinch, keyTarget);
            Assert.IsTrue(key.IsHeld, "The hand takes the key.");
            manager.SelectExit(pinch, keyTarget);
            Assert.IsFalse(key.IsHeld, "The hand lets the key go.");

            // The gesture of the menu.
            GameManager.Instance.StartNewGame();
            yield return null;
            rig.ToggleMenu();
            Assert.AreEqual(0f, Time.timeScale, "The menu stops the game.");
            rig.ToggleMenu();
            Assert.AreEqual(1f, Time.timeScale, "The same gesture goes back to the game.");
        }
    }
}
