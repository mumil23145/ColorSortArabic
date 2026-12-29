extends SceneTree

func _initialize() -> void:
    call_deferred("_run_tests")

func _run_tests() -> void:
    var game_script = load("res://Scripts/Game.gd")
    assert(game_script != null, "Game script must load")
    var game = game_script.new()
    root.add_child(game)
    await process_frame

    assert(game.stacks.size() == 4, "Expected four tubes")
    assert(game.stacks[3].is_empty(), "Fourth tube must start empty")
    assert(game.move_count == 0, "Move count must start at zero")
    assert(game._valid_move(0, 3), "Moving a marble into an empty tube must be valid")

    var original_source_size: int = game.stacks[0].size()
    await game._move_marble(0, 3, false)
    assert(game.stacks[0].size() == original_source_size - 1, "Source must lose one marble")
    assert(game.stacks[3].size() == 1, "Target must gain one marble")
    assert(game.move_count == 1, "Move count must increment")
    assert(game.history.size() == 1, "Move must be recorded for undo")

    await game._undo(false)
    assert(game.stacks[0].size() == original_source_size, "Undo must restore source")
    assert(game.stacks[3].is_empty(), "Undo must empty target")
    assert(game.move_count == 0, "Undo must decrement move count")
    assert(game.history.is_empty(), "Undo must clear move history")

    game._restart()
    assert(game.move_count == 0, "Restart must reset move count")
    assert(game.stacks[3].is_empty(), "Restart must restore initial board")

    game._apply_level(1)
    assert(game.level_index == 1, "Second level must load")
    assert(game.stacks.size() == 4, "Second level must contain four tubes")

    print("Gameplay smoke test passed: load, move, undo, restart, and next level.")
    quit(0)
