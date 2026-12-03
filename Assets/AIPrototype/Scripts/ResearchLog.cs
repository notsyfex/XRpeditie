using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace XRpeditie.Prototype
{
    /// <summary>
    /// Field notes on screen: writes down what the visitor observes, so they can draw a conclusion.
    /// </summary>
    public class ResearchLog : MonoBehaviour
    {
        [SerializeField] private DayNightController _dayNight;
        [SerializeField] private NightCreature _creature;
        [SerializeField] private MeatThrower _thrower;
        [SerializeField] private TMP_Text _notesText;
        [SerializeField] private int _maxNotes = 6;
        [SerializeField] private float _ignoredMeatTime = 8f;

        private readonly List<string> _notes = new List<string>();
        private readonly HashSet<string> _written = new HashSet<string>();
        private float _highlightUntil;

        private void OnEnable()
        {
            _dayNight.Toggled += OnDayNight;
            _creature.Emerged += OnEmerged;
            _creature.ReachedLookout += OnLookout;
            _creature.MeatTaken += OnMeatTaken;
            _creature.WentHome += OnWentHome;
            _thrower.Thrown += OnThrown;
        }

        private void OnDisable()
        {
            _dayNight.Toggled -= OnDayNight;
            _creature.Emerged -= OnEmerged;
            _creature.ReachedLookout -= OnLookout;
            _creature.MeatTaken -= OnMeatTaken;
            _creature.WentHome -= OnWentHome;
            _thrower.Thrown -= OnThrown;
        }

        private void Start()
        {
            Write("start", "Je zit verstopt aan de rand van een open plek. Wat leeft hier?");
        }

        private void Update()
        {
            // Meat that lies in daylight and nobody takes it
            if (!_dayNight.IsNightTarget)
            {
                foreach (Meat meat in Meat.All)
                {
                    if (meat.IsAvailable && meat.TimeOnGround > _ignoredMeatTime)
                    {
                        Write("ignored", "Het vlees blijft liggen. Overdag komt er niets op af.");
                        break;
                    }
                }
            }

            float glow = Mathf.Clamp01((_highlightUntil - Time.time) / 1.5f);
            _notesText.alpha = Mathf.Lerp(0.85f, 1f, glow);
        }

        private void OnDayNight(bool night)
        {
            if (night)
            {
                Write("sunset", "De zon gaat onder. Het wordt stil in het bos...");
            }
            else
            {
                Write("sunrise", "De zon komt weer op.");
            }
        }

        private void OnEmerged()
        {
            Write("emerged", "Er beweegt iets aan de rand van het bos!");
        }

        private void OnLookout()
        {
            Write("lookout", "Een silhouet. Dit dier komt pas tevoorschijn als het donker is.");
            StartCoroutine(WriteLater("eyes", "Zijn ogen weerkaatsen het licht van de maan.", 4f));
        }

        private void OnMeatTaken()
        {
            Write("meat", "Het dier pakt het vlees en neemt het mee: het eet vlees.");
        }

        private void OnWentHome()
        {
            Write("home", "Als het licht wordt, verdwijnt het dier in het bos.");
        }

        private void OnThrown()
        {
            Write("thrown", "Je gooit een stuk vlees op de open plek.");
        }

        private IEnumerator WriteLater(string key, string note, float delay)
        {
            yield return new WaitForSeconds(delay);

            if (_creature.IsOutside)
            {
                Write(key, note);
            }
        }

        private void Write(string key, string note)
        {
            if (!_written.Add(key))
            {
                return;
            }

            _notes.Add(note);

            if (_notes.Count > _maxNotes)
            {
                _notes.RemoveAt(0);
            }

            var text = new System.Text.StringBuilder();

            for (int i = 0; i < _notes.Count; i++)
            {
                bool newest = i == _notes.Count - 1;
                text.Append(newest ? "<color=#F6D58A>" : "<color=#E8E2D0>");
                text.Append("• ").Append(_notes[i]).Append("</color>\n");
            }

            _notesText.text = text.ToString();
            _highlightUntil = Time.time + 1.5f;
        }
    }
}
