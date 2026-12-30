# Game Library and Player Stats Manager

**Student:** Alisha Chaudhary

**Module:** CET2007 

**Scenario:** 1, Game Library and Player Stats Manager


## About
A C# (.NET 8) console program for a small indie game studio. It keeps
track of players, games, hours played and high scores. Data is saved to
files, so nothing is lost when the program closes.

## Features
- Add, view, update and delete players (Standard or Premium)
- Add, view, update and delete games
- Record play sessions and correct statistics
- Search players by ID (binary search) or username (linear search)
- Sort players by username, hours, score or ID
- Compare Bubble sort with the built-in sort
- Show the most active players and top scores
- Export the report to a TXT file
- Badges: Rookie, Silver, Gold and Elite

## Requirements
- Visual Studio 2026
- .NET 8 SDK

## How to run
1. Download or clone this repository.
2. Open 'GameStatsManager.sln' in Visual Studio.
3. Set 'GameStatsManager' as the startup project.
4. Press F5.

## How to use
1. Add a game (option 5).
2. Add a player (option 1).
3. Record a play session (option 9).
4. Search, sort or view reports (options 12 to 17).
5. Enter 0 to exit. Type 'cancel' at a prompt to go back.

## How to run the tests
In Visual Studio, choose Test, then Run All Tests.

## Data files
These are created in a 'Data' folder beside the program.
- 'players.json' - players and their statistics
- 'games.json' - the game library
- 'activity.txt' - log of actions, warnings and errors

## Project structure
- 'Models' - players, games and records
- 'Services' - program rules and reports
- 'Persistence' - JSON saving and loading
- 'Algorithms' - searching and sorting
- 'Factories' - creates players
- 'Interfaces' - storage, sorting and logging contracts
- 'Logging' - writes the log file
- 'UI' - menu and input checks
- 'Exceptions' - custom error messages
- 'GameStatsManager.Tests' - xUnit tests

## Design choices
-OOP: Standard and Premium players inherit from 'Player', and each
  gives its own tier. Premium also shows average play time per game.
- Repository: keeps file code separate from program rules.
- Strategy: lets the sorting method be changed.
- Factory: creates the correct type of player in one place.
- Singleton: one logger writes to the log file.
- Error handling: wrong input is asked for again, and damaged data
  files are backed up.
