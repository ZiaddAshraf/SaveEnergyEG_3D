using System;
using UnityEngine;

namespace SaveEnergyEG
{
    // A read-only view of the existing save data; the room picker never changes progression.
    public sealed class RoomSelectionViewState
    {
        public readonly bool[] Cleared = new bool[3];
        public readonly int[] Stars = new int[3];
        public readonly int[] Scores = new int[3];
        public readonly bool[] HasScore = new bool[3];
        public int CompletedCount { get; private set; }
        public int TotalStars { get; private set; }
        public int RecommendedRoom { get; private set; }
        public bool AllCompleted => CompletedCount == 3;
        public string Heading => AllCompleted ? "All rooms\ncompleted!" : "Choose your\nnext room.";
        public string Description => TotalStars == 15
            ? "Outstanding work. You earned all 15 stars!"
            : AllCompleted ? "Every room is clear. Replay a room to improve your rating."
            : "Explore the home. Find what wastes power.\nKeep the essentials running.";

        public static RoomSelectionViewState FromProgress()
        {
            var cleared = new bool[3];
            var stars = new int[3];
            var scores = new int[3];
            var hasScore = new bool[3];
            for (int room = 0; room < 3; room++)
            {
                cleared[room] = Phase9Progress.IsCleared(room, 0);
                stars[room] = Phase9Progress.BestStars(room, 0);
                scores[room] = Phase9Progress.BestScore(room, 0);
                hasScore[room] = Phase9Progress.HasModernScore(room, 0);
            }
            return Create(cleared, stars, scores, hasScore);
        }

        public static RoomSelectionViewState Create(bool[] cleared, int[] stars, int[] scores, bool[] hasScore)
        {
            if (cleared == null || stars == null || scores == null || hasScore == null ||
                cleared.Length != 3 || stars.Length != 3 || scores.Length != 3 || hasScore.Length != 3)
                throw new ArgumentException("Room selection needs three saved room records.");
            var state = new RoomSelectionViewState { RecommendedRoom = -1 };
            for (int room = 0; room < 3; room++)
            {
                state.Cleared[room] = cleared[room];
                state.Stars[room] = Mathf.Clamp(stars[room], 0, 5);
                state.Scores[room] = Math.Max(0, scores[room]);
                state.HasScore[room] = hasScore[room];
                if (cleared[room]) state.CompletedCount++;
                state.TotalStars += state.Stars[room];
                if (!cleared[room] && state.RecommendedRoom < 0) state.RecommendedRoom = room;
            }
            if (state.CompletedCount == 3 && state.TotalStars < 15)
            {
                state.RecommendedRoom = 0;
                for (int room = 1; room < 3; room++)
                    if (state.Stars[room] < state.Stars[state.RecommendedRoom]) state.RecommendedRoom = room;
            }
            return state;
        }

        public string Tag(int room)
        {
            if (room == RecommendedRoom)
                return AllCompleted ? "IMPROVE YOUR BEST" : room == 0 ? "START HERE" : room == 1 ? "A STEP FURTHER" : "FINAL CHALLENGE";
            return Cleared[room] ? "COMPLETED" : "EXPLORE ANYTIME";
        }
    }
}
