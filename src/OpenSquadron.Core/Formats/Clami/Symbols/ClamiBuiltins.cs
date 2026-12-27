using System.Collections.Frozen;

namespace OpenSquadron.Core.Formats.Clami.Symbols;

/// <summary>
/// The names that the game gives to every script: its builtin functions and constants. They come before the names
/// that the scripts declare.
/// </summary>
/// <remarks>
/// The functions are those of <c>game_BuiltinFuncs_60B470</c>; the constants are those of
/// <c>game_AppConstants_60C0B8</c>, <c>game_CoreConstants_602CE8</c> and <c>game_GameConstants_602F10</c>
/// (<c>src/libs/roguepc/game/game/src</c>).
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#builtin-functions-with-coordinates"/>
public static class ClamiBuiltins
{
    /// <summary>
    /// Gets the names of the builtin functions. A name is a function only in front of <c>(</c>.
    /// </summary>
    public static FrozenSet<string> Functions { get; } = FrozenSet.ToFrozenSet(
    [
        "AddCheat", "Delay", "EnableExplanationLine", "Exit", "GetCheatName", "GetGameData", "GetHighScores",
        "GetNumCheats", "GetNumResModes", "GetResModeInfo", "GetSavedGames", "GetTicks", "GetTime",
        "GetVDEVICE", "GotoBiographies", "GotoCredits", "GotoHighScores", "IsGameInProgress", "PauseGame",
        "Priority", "Random", "RemoveCheat", "SetGameData", "SetGamma", "SetHighScore", "SetSavedGame",
        "ShowAutoHideObjects", "Sleep", "StartGame", "TestVolume", "ViewBackward", "ViewForward",
        "ViewGetNext", "ViewGetPrev", "ViewGoto", "WhichController", "anm_AnimPlay", "anm_AnimSetRate",
        "ctl_JoystickGetB", "ctl_JoystickGetPOV", "ctl_JoystickGetX", "ctl_JoystickGetXRot",
        "ctl_JoystickGetY", "ctl_JoystickGetYRot", "ctl_JoystickGetZ", "ctl_JoystickGetZRot",
        "ctl_JoystickRead", "ctl_KeyboardGetKeyState", "ctl_KeyboardQuery", "ctl_KeyboardRead",
        "ctl_KeyboardReadScanCode", "ctl_KeyboardScanToString", "ctl_MouseDeselectOff", "ctl_MouseDeselectOn",
        "ctl_MouseGetB", "ctl_MouseGetX", "ctl_MouseGetY", "ctl_MouseGetZ", "ctl_MouseHide",
        "ctl_MouseRestore", "ctl_MouseSet", "ctl_MouseSetXY", "ctl_MouseShow", "dbs_DatabaseClose",
        "dbs_DatabaseOpen", "dbs_FieldCount", "dbs_FieldGet", "dbs_FieldSize", "dbs_IndexCreate",
        "dbs_RecordCount", "dbs_RecordGet", "dbs_RecordSeek", "dbs_RecordSize", "dbs_RecordTell",
        "gra_BlitRawScreen", "gra_DrawBox", "gra_DrawBoxAlpha", "gra_DrawLine", "gra_DrawRect",
        "gra_DrawRectAlpha", "gra_RefreshRect", "gra_XYPrintTres", "gra_XYPrintf", "log_printf", "memset",
        "obj_ObjectActivate", "obj_ObjectFind", "obj_ObjectGetCurrent", "obj_ObjectGetHilite",
        "obj_ObjectGetVal", "obj_ObjectSetVal", "prc_FilterDatabase", "prc_SortDatabase", "printf",
        "reg_RegistryReadData", "reg_RegistryReadString", "reg_RegistryReadValue", "reg_RegistrySetEntry",
        "reg_RegistryWriteData", "reg_RegistryWriteString", "reg_RegistryWriteValue", "sou_SoundGetHVol",
        "sou_SoundGetVol", "sou_SoundLoad", "sou_SoundLoadAllSounds", "sou_SoundSetHVol", "sou_SoundSetVol",
        "sou_SoundStart", "sou_SoundStop", "sou_SoundStopAll", "sprintf", "sscanf", "str_ReadHexLong",
        "str_ReadLine", "str_ReadLong", "str_ReadToken", "str_SkipLines", "str_SkipTokens", "strcat",
        "strcmpi", "strcpy", "strlen", "strstri", "wor_CursorFree", "wor_CursorLoad", "wor_FontFree",
        "wor_FontLoad", "wor_GetCurrentDisk", "wor_GetStartupDisk", "wor_SetDiskMessage",
    ], StringComparer.Ordinal);

    /// <summary>
    /// Gets the names of the constants.
    /// </summary>
    public static FrozenSet<string> Constants { get; } = FrozenSet.ToFrozenSet(
    [
        "ANIM_GETVAL_stream_status", "ANIM_SETVAL_framerate", "ANIM_SETVAL_source_anim", "AUDIO", "AUDIO_MAX",
        "AUTO_LEVEL_ENABLED", "AUTO_ROLL_ENABLED", "AXISFN_ACCEL", "AXISFN_MAX", "AXISFN_PAN_CAM_HORIZ",
        "AXISFN_PAN_CAM_VERT", "AXISFN_PITCH", "AXISFN_TURN", "BRIGHTNESS", "COL_black", "COL_blue",
        "COL_cyan", "COL_green", "COL_magenta", "COL_red", "COL_white", "COL_yellow", "CONTROL",
        "CONTROLLER_AXIS_POV", "CONTROLLER_AXIS_X", "CONTROLLER_AXIS_XROT", "CONTROLLER_AXIS_Y",
        "CONTROLLER_AXIS_YROT", "CONTROLLER_AXIS_Z", "CONTROLLER_AXIS_ZROT", "CONTROLLER_MISC_MAX",
        "CONTROLLER_POV_DOWN", "CONTROLLER_POV_LEFT", "CONTROLLER_POV_RIGHT", "CONTROLLER_POV_UP",
        "CONTROL_AXIS", "CONTROL_MAX", "CONTROL_MISC", "CUR_PLAYER", "D3D_SOUND_ENABLED", "DIK_DOWN",
        "DIK_LEFT", "DIK_RIGHT", "DIK_UP", "EFFECTS_VOLUME", "ENABLED", "FALSE", "FIELD_GETVAL_text",
        "FIELD_SETVAL_text", "FORCE_FEEDBACK_ENABLED", "GAMMA_CORRECTION", "GENERAL", "GENERAL_MAX",
        "GET_DEFAULT", "GRAPHIC_GETVAL_bricon", "GRAPHIC_GETVAL_final_opacity", "GRAPHIC_GETVAL_render_frame",
        "GRAPHIC_GETVAL_rotate_flip", "GRAPHIC_GETVAL_source_cr", "GRAPHIC_GETVAL_source_image",
        "GRAPHIC_SETVAL_bricon", "GRAPHIC_SETVAL_clear", "GRAPHIC_SETVAL_clone",
        "GRAPHIC_SETVAL_final_opacity", "GRAPHIC_SETVAL_render_frame", "GRAPHIC_SETVAL_rotate_flip",
        "GRAPHIC_SETVAL_source_cr", "GRAPHIC_SETVAL_source_image", "HIRES_SOUND_ENABLED",
        "IMMORTAL_CROSSHAIR", "JOYSTICK", "JOY_but1", "JOY_but2", "JOY_down", "JOY_left", "JOY_right",
        "JOY_up", "KEYBOARD_1", "KEYBOARD_2", "KEYBOARD_3", "KEYFN_BRAKES", "KEYFN_CAMERA_0",
        "KEYFN_CAMERA_1", "KEYFN_CAMERA_2", "KEYFN_CAMERA_CYCLE", "KEYFN_CAMERA_DROP", "KEYFN_CAMERA_ROTATE",
        "KEYFN_DOWN", "KEYFN_FIRE_MAIN", "KEYFN_FIRE_MODE", "KEYFN_FIRE_SECONDARY", "KEYFN_LEFT_BRAKE",
        "KEYFN_MAX", "KEYFN_PAN_CAM_DOWN", "KEYFN_PAN_CAM_LEFT", "KEYFN_PAN_CAM_RIGHT", "KEYFN_PAN_CAM_UP",
        "KEYFN_PAUSE", "KEYFN_PITCH_DOWN", "KEYFN_PITCH_UP", "KEYFN_PRESET_PITCAM_BACK",
        "KEYFN_PRESET_PITCAM_FRONT", "KEYFN_PRESET_PITCAM_LEFT", "KEYFN_PRESET_PITCAM_RIGHT",
        "KEYFN_RIGHT_BRAKE", "KEYFN_ROLL", "KEYFN_SPECIAL", "KEYFN_THRUST", "KEYFN_UP", "KEYFN_YAW_LEFT",
        "KEYFN_YAW_RIGHT", "KEY_ctrl", "KEY_down", "KEY_left", "KEY_pgdn", "KEY_pgup", "KEY_right", "KEY_up",
        "LOAD_DATA", "MAX_CHEAT_STRLEN", "MAX_NUM_CHEATS", "MAX_PLAYERNAME", "MOUSE", "MUSIC_VOLUME", "NULL",
        "NUM_PLAYERS", "OBJECT_GETVAL_back_color", "OBJECT_GETVAL_bord_color", "OBJECT_GETVAL_bord_spacing",
        "OBJECT_GETVAL_bord_thickness", "OBJECT_GETVAL_bounds", "OBJECT_GETVAL_enable",
        "OBJECT_GETVAL_fore_color", "OBJECT_GETVAL_name", "OBJECT_GETVAL_polypoint", "OBJECT_GETVAL_select",
        "OBJECT_GETVAL_value", "OBJECT_SETVAL_back_color", "OBJECT_SETVAL_bord_color",
        "OBJECT_SETVAL_bord_spacing", "OBJECT_SETVAL_bord_thickness", "OBJECT_SETVAL_bounds",
        "OBJECT_SETVAL_enable", "OBJECT_SETVAL_fore_color", "OBJECT_SETVAL_polypoint", "OBJECT_SETVAL_select",
        "OBJECT_SETVAL_slide", "OBJECT_SETVAL_value", "OVERLAYS_ENABLED", "PASSCODE", "PLAYER",
        "PLAYER_CLONE", "PLAYER_CREATE", "PLAYER_DATA", "PLAYER_DATA_BRONZE", "PLAYER_DATA_GOLD",
        "PLAYER_DATA_LEVEL", "PLAYER_DATA_LOADED_BACKUP", "PLAYER_DATA_NAME", "PLAYER_DATA_RANK",
        "PLAYER_DATA_SILVER", "PLAYER_DELETE", "PLAYER_MAX", "RESOLUTION", "RES_1024X768", "RES_1280X1024",
        "RES_320X200", "RES_320X240", "RES_320X400", "RES_512X384", "RES_640X400", "RES_640X480",
        "RES_800X600", "SAVE_DATA", "SCROLL_GETVAL_scroll_y", "SCROLL_GETVAL_source_database",
        "SCROLL_SETVAL_clear", "SCROLL_SETVAL_scroll_y", "SCROLL_SETVAL_source_database", "SEEK_CUR",
        "SEEK_END", "SEEK_SET", "SENSITIVITY", "SUBTITLES_ENABLED", "TEXT_GETVAL_alignment",
        "TEXT_GETVAL_final_opacity", "TEXT_GETVAL_font", "TEXT_GETVAL_source_database",
        "TEXT_GETVAL_source_text", "TEXT_GETVAL_target_text", "TEXT_GETVAL_text_bottom",
        "TEXT_SETVAL_alignment", "TEXT_SETVAL_clear", "TEXT_SETVAL_final_opacity", "TEXT_SETVAL_font",
        "TEXT_SETVAL_source_database", "TEXT_SETVAL_source_text", "TRACKBALL", "TRUE",
        "TXT_CONTROL_NOT_ASSIGNED", "TXT_CONTROL_NO_CONTROL", "TXT_GENERAL_NO_PASSCODE",
        "TXT_GENERAL_PASSCODE_ACCEPTED", "TXT_GENERAL_PASSCODE_INSTRUCTION", "TXT_GENERAL_PASSCODE_PROMPT",
        "TXT_GENERAL_PASSCODE_REJECTED", "TXT_GENERAL_PASSLIST_HEAD_1", "TXT_GENERAL_PASSLIST_HEAD_2",
        "TXT_JOYSTICK_AXIS_HAT_PROMPT", "TXT_JOYSTICK_BUTTON_PROMPT", "TXT_JOYSTICK_HAT_DOWN_TEXT",
        "TXT_JOYSTICK_HAT_LEFT_TEXT", "TXT_JOYSTICK_HAT_RIGHT_TEXT", "TXT_JOYSTICK_HAT_SWITCH_TEXT",
        "TXT_JOYSTICK_HAT_UP_TEXT", "TXT_JOYSTICK_X_ROTATION_TEXT", "TXT_JOYSTICK_Y_ROTATION_TEXT",
        "TXT_JOYSTICK_Z_ROTATION_TEXT", "TXT_KEYBOARD_GETKEY_PROMPT", "TXT_LOGIN_INTRO_PROMPT_1",
        "TXT_LOGIN_INTRO_PROMPT_2", "TXT_LOGIN_LOADERROR", "TXT_LOGIN_NEWNAME_PROMPT",
        "TXT_LOGIN_REMOVE_PROMPT", "TXT_LOGIN_SHORT_LEVELNAME_1", "TXT_LOGIN_SHORT_LEVELNAME_10",
        "TXT_LOGIN_SHORT_LEVELNAME_11", "TXT_LOGIN_SHORT_LEVELNAME_12", "TXT_LOGIN_SHORT_LEVELNAME_13",
        "TXT_LOGIN_SHORT_LEVELNAME_14", "TXT_LOGIN_SHORT_LEVELNAME_15", "TXT_LOGIN_SHORT_LEVELNAME_16",
        "TXT_LOGIN_SHORT_LEVELNAME_2", "TXT_LOGIN_SHORT_LEVELNAME_3", "TXT_LOGIN_SHORT_LEVELNAME_4",
        "TXT_LOGIN_SHORT_LEVELNAME_5", "TXT_LOGIN_SHORT_LEVELNAME_6", "TXT_LOGIN_SHORT_LEVELNAME_7",
        "TXT_LOGIN_SHORT_LEVELNAME_8", "TXT_LOGIN_SHORT_LEVELNAME_9", "TXT_LOGIN_SHORT_RANK_0",
        "TXT_LOGIN_SHORT_RANK_1", "TXT_LOGIN_SHORT_RANK_10", "TXT_LOGIN_SHORT_RANK_11",
        "TXT_LOGIN_SHORT_RANK_12", "TXT_LOGIN_SHORT_RANK_13", "TXT_LOGIN_SHORT_RANK_14",
        "TXT_LOGIN_SHORT_RANK_15", "TXT_LOGIN_SHORT_RANK_2", "TXT_LOGIN_SHORT_RANK_3",
        "TXT_LOGIN_SHORT_RANK_4", "TXT_LOGIN_SHORT_RANK_5", "TXT_LOGIN_SHORT_RANK_6",
        "TXT_LOGIN_SHORT_RANK_7", "TXT_LOGIN_SHORT_RANK_8", "TXT_LOGIN_SHORT_RANK_9", "TXT_LOGIN_TOOMANY",
        "TXT_LOGIN_USEDNAME", "TXT_MOJOY_AXIS_PROMPT", "TXT_MOJOY_BUTTON_TEXT", "TXT_MOJOY_X_AXIS_TEXT",
        "TXT_MOJOY_X_Y_AXIS_TEXT", "TXT_MOJOY_Y_AXIS_TEXT", "TXT_MOJOY_Z_AXIS_TEXT",
        "TXT_MOUSE_BUTTON_PROMPT", "TXT_SLIDER_ADJUST_PROMPT", "TXT_VIDEO_NO_RESOLUTION", "VIDEO",
        "VIDEO_MAX", "VIDEO_RES_MAX", "VIEWGOTO_FLAG_nohistory", "VIEWGOTO_FLAG_norestart", "VOICE_VOLUME",
        "VSYNC_ENABLED", "X_FLIP", "Y_FLIP", "Z_FLIP",    ], StringComparer.Ordinal);
}
