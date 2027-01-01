using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    public sealed class ChatMessage
    {
        /// <summary>Assigned by the server. 0 for a local draft.</summary>
        public readonly long Id;
        /// <summary>0 for messages from other members.</summary>
        public readonly long Key;
        public readonly int AuthorId;
        public readonly string Text;
        /// <summary>0 for a plain text message.</summary>
        public readonly long RallyId;

        public ChatMessage(long id, long key, int authorId, string text, long rallyId = 0)
        {
            Id = id;
            Key = key;
            AuthorId = authorId;
            Text = text;
            RallyId = rallyId;
        }
    }

    public enum ChatState
    {
        Delivered,
        Pending,
        Failed
    }

    public readonly struct ChatEntry
    {
        public readonly ChatMessage Message;
        public readonly ChatState State;

        public ChatEntry(ChatMessage message, ChatState state)
        {
            Message = message;
            State = state;
        }
    }

    public static class ChatRules
    {
        public const int MaxLength = 120;

        public static bool TryNormalize(string text, out string normalized)
        {
            normalized = text != null ? text.Trim() : string.Empty;
            return normalized.Length > 0 && normalized.Length <= MaxLength;
        }
    }

    /// <summary>Scripted replies from other members. Not localized, since players type these themselves.</summary>
    internal sealed class ChatScript
    {
        private readonly struct Reply
        {
            public readonly double DueAt;
            public readonly int AuthorId;
            public readonly string Text;

            public Reply(double dueAt, int authorId, string text)
            {
                DueAt = dueAt;
                AuthorId = authorId;
                Text = text;
            }
        }

        private const double FirstReplyDelay = 2.5;
        private const double SecondReplyDelay = 5.5;
        private const double ThanksDelay = 1.5;

        private static readonly string[] Opening =
        {
            "Morning all. Two camps north of my base are free, take them",
            "Reminder: archers do badly against cavalry, check the garrison first",
            "Lost my siege at a stronghold last night. Do not go there alone"
        };
        private static readonly string[] Greetings = { "Hey!", "Hi, welcome back", "Hello there" };
        private static readonly string[] Answers =
        {
            "Not sure, ask an officer", "I would scout it first", "Yes, but bring more infantry", "Depends on the garrison"
        };
        private static readonly string[] Remarks =
        {
            "Got it", "Sounds good", "On my way", "Nice one", "Same here", "Let me finish this march first"
        };

        private static readonly string[] Alarms =
        {
            "They are coming for my base. I need troops, fast!", "My scouts see an army on its way to me. Can anyone help?"
        };
        private static readonly string[] Thanks = { "You saved my base. I owe you one", "We held them off, thanks to you!" };

        private readonly int[] _speakers;
        private readonly List<Reply> _replies = new List<Reply>();
        private int _turn;

        public ChatScript(MapNode[] allies)
        {
            _speakers = Array.ConvertAll(allies, node => node.Resident.PlayerId);
        }

        public void Open(Action<int, string> post)
        {
            foreach (var line in Opening) post(NextSpeaker(), line);
        }

        public void OnPlayerMessage(string text, double now)
        {
            var lines = IsGreeting(text) ? Greetings : text.IndexOf('?') >= 0 ? Answers : Remarks;
            _replies.Add(new Reply(now + FirstReplyDelay, NextSpeaker(), lines[_turn % lines.Length]));
            if (_turn % 2 == 0) _replies.Add(new Reply(now + SecondReplyDelay, NextSpeaker(), Remarks[_turn % Remarks.Length]));
        }

        public void OnAttack(int memberId, double now) => _replies.Add(new Reply(now, memberId, Alarms[_turn++ % Alarms.Length]));

        public void OnAttackEnded(int memberId, DefenceResult result, double now)
        {
            var text = result.HasHelped
                ? result.IsHeld ? Thanks[_turn++ % Thanks.Length] : "They broke through. Thank you for trying"
                : result.IsHeld ? "I held them off alone. Barely" : "They took my supplies. Nobody came in time";
            _replies.Add(new Reply(now + ThanksDelay, memberId, text));
        }

        public void Tick(double now, Action<int, string> post)
        {
            for (var i = 0; i < _replies.Count;)
            {
                var reply = _replies[i];
                if (reply.DueAt > now)
                {
                    i++;
                    continue;
                }
                _replies.RemoveAt(i);
                post(reply.AuthorId, reply.Text);
            }
        }

        private int NextSpeaker()
        {
            _turn++;
            return _speakers[_turn * 7 % _speakers.Length];
        }

        private static bool IsGreeting(string text) =>
            text.StartsWith("hi", StringComparison.OrdinalIgnoreCase) && (text.Length == 2 || !char.IsLetter(text[2])) ||
            text.StartsWith("hey", StringComparison.OrdinalIgnoreCase) ||
            text.StartsWith("hello", StringComparison.OrdinalIgnoreCase);
    }
}
