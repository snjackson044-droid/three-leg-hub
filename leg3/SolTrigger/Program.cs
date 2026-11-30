// SolTrigger — the C# mimic of SOL-TriggerCognitionApp
// (Leg 1, C++).
//
// Same architecture as the original: a SOL_Trigger state machine
// — DISABLED, ARMED, TRIGGERED, COOLDOWN — driven by a loop
// that reads one line at a time and dispatches it. Only the
// language changed.
//
// Notes on fidelity:
// - Commands are matched exactly. There is no lowercasing and
//   no trimming: "ARM", "Fire" and " arm " are all invalid.
// - Some commands are silent when the state does not allow
//   them: firing while not armed does nothing, cooling down
//   while not triggered does nothing, and updating while not
//   in cooldown does nothing. The port stays silent the same
//   way.
// - The banner says "State: IDLE" even though the trigger
//   starts DISABLED. That is the original's own wording, kept
//   as written.
// - On end of input the C++ keeps looping, printing its "> "
//   prompt and "Invalid command" again and again. The port does
//   the same: a closed input is read as an empty line, and an
//   empty line is an invalid command.

using System;

namespace SolTriggerApp
{
    enum SolTriggerState
    {
        Armed,
        Triggered,
        Cooldown,
        Disabled
    }

    class SolTrigger
    {
        private string _triggerName;
        private SolTriggerState _currentState;
        private int _cooldownCounter;

        public SolTrigger(string name)
        {
            _triggerName = name;
            _currentState = SolTriggerState.Disabled;
            _cooldownCounter = 0;
        }

        public void Arm()
        {
            _currentState = SolTriggerState.Armed;
            Console.Write(_triggerName + " armed.\n");
        }

        public void Fire()
        {
            if (_currentState == SolTriggerState.Armed)
            {
                _currentState = SolTriggerState.Triggered;
                Console.Write(_triggerName + " TRIGGERED!\n");
                _cooldownCounter = 3;
            }
        }

        public void Cooldown()
        {
            if (_currentState == SolTriggerState.Triggered)
            {
                _currentState = SolTriggerState.Cooldown;
            }
        }

        public void Disable()
        {
            _currentState = SolTriggerState.Disabled;
            Console.Write(_triggerName + " disabled.\n");
        }

        public void Update()
        {
            if (_currentState == SolTriggerState.Cooldown)
            {
                if (_cooldownCounter > 0)
                {
                    _cooldownCounter--;
                    Console.Write(_triggerName + " cooling down: " + _cooldownCounter + "\n");
                }
                else
                {
                    _currentState = SolTriggerState.Armed;
                    Console.Write(_triggerName + " re-armed.\n");
                }
            }
        }

        public void Status()
        {
            Console.Write(_triggerName + " status check.\n");
        }
    }

    class Program
    {
        static int Main()
        {
            SolTrigger sol = new SolTrigger("SOL_PRIMARY");
            string input;

            Console.Write("SOL Trigger Engine Started\n");
            Console.Write("State: IDLE\n");

            while (true)
            {
                Console.Write("> ");
                Console.Out.Flush();
                // A closed input reads as an empty line, which is
                // an invalid command — the way the C++ loops on a
                // failed getline.
                string? line = Console.ReadLine();
                input = line ?? "";

                if (input == "arm")
                {
                    sol.Arm();
                }
                else if (input == "fire")
                {
                    sol.Fire();
                }
                else if (input == "cooldown")
                {
                    sol.Cooldown();
                }
                else if (input == "update")
                {
                    sol.Update();
                }
                else if (input == "disable")
                {
                    sol.Disable();
                }
                else if (input == "exit")
                {
                    break;
                }
                else
                {
                    Console.Write("Invalid command\n");
                }
            }

            return 0;
        }
    }
}
