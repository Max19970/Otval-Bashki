using System;
using System.Collections.Generic;

namespace Otval.StateMachine
{
    public sealed class StateMachine
    {
        private StateNode current;
        private readonly Dictionary<Type, StateNode> nodes = new();
        private readonly HashSet<ITransition> anyTransitions = new();

        public void Update()
        {
            var transition = GetTransition();
            if (transition != null)
            {
                ChangeState(transition.To);
            }

            current?.State?.Update();
        }

        public void FixedUpdate()
        {
            current?.State?.FixedUpdate();
        }

        public void SetState(IState state)
        {
            current = GetOrAddNode(state);
            current.State?.OnEnter();
        }

        private void ChangeState(IState state)
        {
            if (current != null && state == current.State)
            {
                return;
            }

            var previousState = current?.State;
            var nextState = GetOrAddNode(state).State;

            previousState?.OnExit();
            nextState?.OnEnter();
            current = GetOrAddNode(state);
        }

        private ITransition GetTransition()
        {
            foreach (var transition in anyTransitions)
            {
                if (transition.Condition.Evaluate())
                {
                    return transition;
                }
            }

            if (current == null)
            {
                return null;
            }

            foreach (var transition in current.Transitions)
            {
                if (transition.Condition.Evaluate())
                {
                    return transition;
                }
            }

            return null;
        }

        public void AddTransition(IState from, IState to, IPredicate condition)
        {
            GetOrAddNode(from).AddTransition(GetOrAddNode(to).State, condition);
        }

        public void AddAnyTransition(IState to, IPredicate condition)
        {
            anyTransitions.Add(new Transition(GetOrAddNode(to).State, condition));
        }

        private StateNode GetOrAddNode(IState state)
        {
            if (!nodes.TryGetValue(state.GetType(), out var node))
            {
                node = new StateNode(state);
                nodes.Add(state.GetType(), node);
            }

            return node;
        }

        private sealed class StateNode
        {
            public StateNode(IState state)
            {
                State = state;
                Transitions = new HashSet<ITransition>();
            }

            public IState State { get; }
            public HashSet<ITransition> Transitions { get; }

            public void AddTransition(IState to, IPredicate condition)
            {
                Transitions.Add(new Transition(to, condition));
            }
        }
    }
}
