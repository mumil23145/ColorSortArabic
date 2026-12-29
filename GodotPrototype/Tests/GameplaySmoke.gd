extends SceneTree

var failures: int = 0

func _initialize() -> void:
    call_deferred("_run_tests")

func _check(condition: bool, message: String) -> void:
    if condition:
        print("PASS: ", message)
    else:
        failures += 1
        push_error("FAIL: " + message)

func _run_tests() -> void:
    var game_script = load("res://Scripts/Game.gd")
    _check(game_script != null, "Game script loads")
    if game_script == null:
        _finish()
        return

    var game = game_script.new()
    root.add_child(game)
    await process_frame

    _check(game.stacks.size() == 4, "Four tubes are created")
    if game.stacks.size() != 4:
        _finish()
        return
    _check(game.stacks[3].is_empty(), "Fourth tube starts empty")
    _check(game.move_count == 0, "Move count starts at zero")
    _check(game._valid_move(0, 3), "Move into empty tube is valid")

    var original_source_size: int = game.stacks[0].size()
    game._move_marble(0, 3, false)
    _check(game.stacks[0].size() == original_source_size - 1, "Source loses one marble")
    _check(game.stacks[3].size() == 1, "Target gains one marble")
    _check(game.move_count == 1, "Move counter increments")
    _check(game.history.size() == 1, "Move is recorded")

    game._undo(false)
    _check(game.stacks[0].size() == original_source_size, "Undo restores source")
    _check(game.stacks[3].is_empty(), "Undo empties target")
    _check(game.move_count == 0, "Undo decrements move counter")
    _check(game.history.is_empty(), "Undo clears history")

    game._restart()
    _check(game.move_count == 0, "Restart resets move counter")
    _check(game.stacks[3].is_empty(), "Restart restores initial board")

    game._apply_level(1)
    _check(game.level_index == 1, "Second level loads")
    _check(game.stacks.size() == 4, "Second level has four tubes")
    _finish()

func _finish() -> void:
    if failures == 0:
        print("Gameplay smoke tests passed.")
        quit(0)
    else:
        push_error("Gameplay smoke tests failed: %d" % failures)
        quit(1)
