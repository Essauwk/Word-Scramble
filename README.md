
# Word Scramble Game 🧩

[![Unity Version](https://img.shields.io/badge/Unity-2022.3+-blue.svg?style=for-the-badge&logo=unity)](https://unity.com/)
[![Language](https://img.shields.io/badge/Language-C%23-green.svg?style=for-the-badge&logo=c-sharp)](https://learn.microsoft.com/en-us/dotnet/csharp/)
[![Platform](https://img.shields.io/badge/Platform-Mobile%20%2F%20PC-orange.svg?style=for-the-badge)](https://unity.com/)

A polished, interactive, and educational word puzzle game built in Unity. Players are challenged to test their vocabulary and cognitive speed by rearranging scrambled letters to form correct words before the timer runs out!


## ✨ Key Features

*   **Smart Word Shuffling:** Utilizes a robust anagram/shuffling algorithm ensuring that letters are randomized effectively without accidentally forming the original word.
*   **Hint & Skip System:** Integrated mechanics allowing players to reveal letters or skip challenging words at the cost of score points.
*   **Category & Difficulty Modes:** Scalable system supporting multiple word categories (e.g., Animals, Tech, Countries) and lengths.
*   **Score Tracking & Streaks:** Rewarding combo system that tracks consecutive correct answers and updates high scores.
*   **Dynamic UI & TextMeshPro:** Highly responsive UI layouts with animations for smooth letter selections and feedback transitions.

---

## 🛠️ Technical Stack & Architecture

*   **Engine:** Unity Engine (C#)
*   **UI System:** Unity UI & TextMeshPro for crisp typography.
*   **Architecture & Best Practices:**
    *   **Data-Driven Design:** Words and categories are managed efficiently (e.g., via JSON, Text files, or ScriptableObjects) making it easy to expand the vocabulary list.
    *   **State Management:** Clear separation between game states (`SetupWord`, `PlayerInput`, `Validation`, `GameOver`).
    *   **Optimal String Handling:** Clean and memory-efficient C# string/array operations to handle letter scrambling and input validation.

---

## 🚀 Getting Started

Follow these steps to run the project locally:

### Prerequisites
*   Unity Hub installed.
*   **Unity 2022.3 LTS** or higher recommended.

### Setup & Installation
1. Clone the repository:
```bash
   git clone [https://github.com/Essauwk/Word-Scramble.git](https://github.com/Essauwk/Word-Scramble.git)

```

2. Open **Unity Hub**.
3. Click **Add** -> **Add project from disk**.
4. Select the cloned folder and open it.
5. Open the main scene under `Assets/Scenes/` and press **Play**!

---

## 🕹️ How To Play

1. Select your preferred category or difficulty level.
2. Look at the scrambled letters displayed on the screen.
3. Type or click the letters in the correct order to spell the hidden word.
4. Submit your answer before the timer expires to maintain your win streak!

---

## 👤 Author

* **Mahmoud Essa** - *Software Developer* - [GitHub](https://www.google.com/search?q=https://github.com/Essauwk) | [LinkedIn](https://www.google.com/search?q=https://linkedin.com/in/mahmoud-essa-wk07)

---

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](https://www.google.com/search?q=LICENSE) file for details.

```
