using System.Linq;
using NUnit.Framework;
using WarTable.Core;

namespace WarTable.Tests
{
    public sealed class ChatTests : ClientServerTest
    {
        [Test]
        public void Message_IsVisibleBeforeTheServerAnswers()
        {
            Assert.That(_client.SendChat("  Need help  "), Is.True);
            Assert.That(_client.Chat, Has.Count.EqualTo(1));
            Assert.That(_client.Chat[0].State, Is.EqualTo(ChatState.Pending));
            Assert.That(_client.Chat[0].Message.Text, Is.EqualTo("Need help"));

            Advance(0.5);
            Assert.That(_client.Chat, Has.Count.EqualTo(1));
            Assert.That(_client.Chat[0].State, Is.EqualTo(ChatState.Delivered));
            Assert.That(_client.Marches, Is.Empty);
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy));
        }

        [Test]
        public void BadText_IsNotSent()
        {
            Assert.That(_client.SendChat(null), Is.False);
            Assert.That(_client.SendChat("   "), Is.False);
            Assert.That(_client.SendChat(new string('x', ChatRules.MaxLength + 1)), Is.False);
            Assert.That(_client.SendChat(new string('x', ChatRules.MaxLength)), Is.True);
            Assert.That(_client.Chat, Has.Count.EqualTo(1));
        }

        [Test]
        public void MessagesWrittenOffline_GoOutOnReconnectInOrder()
        {
            _network.Offline = true;
            Advance(1);
            _client.SendChat("one");
            _client.SendChat("two");
            Advance(60);
            Assert.That(_client.Chat.All(entry => entry.State == ChatState.Pending), Is.True);
            Assert.That(_server.Chat, Is.Empty);

            _network.Offline = false;
            Advance(1);
            Assert.That(_server.Chat.Select(message => message.Text), Is.EqualTo(new[] { "one", "two" }));
            AssertSameAsServer();
        }

        [Test]
        public void ConnectionLostRightAfterAccept_DoesNotDuplicateTheMessage()
        {
            _client.SendChat("once");
            Advance(0.12); // accepted, but the answer is not here yet
            Assert.That(_server.Chat, Has.Count.EqualTo(1));
            Assert.That(_client.Chat[0].State, Is.EqualTo(ChatState.Pending));

            _network.Offline = true;
            Advance(0.2);
            _network.Offline = false;
            Advance(1);
            Assert.That(_server.Chat, Has.Count.EqualTo(1));
            AssertSameAsServer();
        }

        [Test]
        public void MessageThatNeverArrived_FailsAndCanBeSentAgain()
        {
            var failures = 0;
            _client.ChatFailed += () => failures++;
            _network.LossRate = 1;
            _client.SendChat("hello?");
            Advance(60);
            Assert.That(_client.Chat[0].State, Is.EqualTo(ChatState.Pending), "no verdict without the server");

            _network.LossRate = 0;
            Advance(3);
            Assert.That(failures, Is.EqualTo(1));
            Assert.That(_client.Chat[0].State, Is.EqualTo(ChatState.Failed));
            Assert.That(_client.FailedChatCount, Is.EqualTo(1));

            _network.Offline = true;
            Advance(1);
            _network.Offline = false;
            Advance(30);
            Assert.That(_client.Chat[0].State, Is.EqualTo(ChatState.Failed));
            Assert.That(failures, Is.EqualTo(1));
            Assert.That(_server.Chat, Is.Empty);

            _client.RetryFailedChat();
            Assert.That(_client.Chat[0].State, Is.EqualTo(ChatState.Pending));
            Advance(1);
            Assert.That(_client.FailedChatCount, Is.Zero);
            Assert.That(_server.Chat, Has.Count.EqualTo(1));
            AssertSameAsServer();
        }

        [Test]
        public void DeliveredMessageWithLostAnswers_IsNotReportedAsFailed()
        {
            var failures = 0;
            _client.ChatFailed += () => failures++;
            _client.SendChat("got it?");
            Advance(0.12);
            _network.LossRate = 1;
            Advance(60);
            _network.LossRate = 0;
            Advance(3);

            Assert.That(failures, Is.Zero);
            Assert.That(_server.Chat, Has.Count.EqualTo(1));
            AssertSameAsServer();
        }

        [Test]
        public void LossyNetwork_DeliversEveryMessageExactlyOnce([Range(1, 40)] int seed)
        {
            Start(new NetworkConditions { Latency = 0.15, Jitter = 0.1, LossRate = 0.35 }, seed);
            var texts = new[] { "a", "b", "c", "d", "e" };
            foreach (var text in texts)
            {
                _client.SendChat(text);
                Advance(0.7);
                if (text == "c") _network.Offline = true;
                Advance(1);
                _network.Offline = false;
            }

            Advance(60);
            _network.LossRate = 0;
            Advance(30);
            _client.RetryFailedChat();
            Advance(3);

            Assert.That(_server.Chat.Select(message => message.Text), Is.EquivalentTo(texts));
            AssertSameAsServer();
        }

        [Test]
        public void Members_OpenTheChatAndReply()
        {
            Start(GoodNetwork(), seed: 1, AllianceRoster.Generate(6320));
            var opening = _client.Chat.Count;
            Assert.That(opening, Is.GreaterThan(0), "the history comes with the first snapshot");

            _client.SendChat("Hello");
            Advance(10);
            Assert.That(_client.Chat.Count, Is.GreaterThan(opening + 1));
            Assert.That(_client.Chat[opening].Message.AuthorId, Is.EqualTo(AllianceRoster.PlayerId));
            Assert.That(_client.Chat[opening + 1].Message.AuthorId, Is.Not.EqualTo(AllianceRoster.PlayerId));
            AssertSameAsServer();
        }

        [Test]
        public void RepliesMissedOffline_ArriveAfterReconnecting()
        {
            Start(GoodNetwork(), seed: 1, AllianceRoster.Generate(6320));
            _client.SendChat("Anyone here?");
            Advance(0.5);
            var before = _client.Chat.Count;
            _network.Offline = true;
            Advance(20);
            Assert.That(_client.Chat, Has.Count.EqualTo(before));

            _network.Offline = false;
            Advance(1);
            Assert.That(_client.Chat.Count, Is.GreaterThan(before));
            AssertSameAsServer();
        }

        private void AssertSameAsServer()
        {
            Assert.That(_client.Chat.All(entry => entry.State == ChatState.Delivered), Is.True);
            Assert.That(_client.Chat.Select(entry => entry.Message.Id), Is.EqualTo(_server.Chat.Select(message => message.Id)));
        }
    }
}
