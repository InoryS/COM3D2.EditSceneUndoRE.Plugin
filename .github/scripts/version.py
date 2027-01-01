#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Function: 读取插件版本号 / Print the plugin version
"""打印插件版本号。

版本号的唯一来源是 `COM3D2.EditSceneUndoRE.Plugin/COM3D2.EditSceneUndoRE.Plugin.cs` 里的
`public const string PluginVersion` 常量；.csproj 也从同一个常量推导程序集版本。

发版时只需改这一处再打同名 tag，脚本会把常量和 tag 对比，漏改版本号直接失败。

The single source of truth is the `PluginVersion` constant in the plugin entry class.
A release compares it against the tag, so a forgotten bump fails instead of shipping
a mislabeled archive.
"""

import os
import re
import sys

DEFAULT_SOURCE = os.path.join(
    "COM3D2.EditSceneUndoRE.Plugin", "COM3D2.EditSceneUndoRE.Plugin.cs"
)

VERSION_PATTERN = re.compile(
    r'(?:public\s+)?const\s+string\s+PluginVersion\s*=\s*"([0-9][0-9.]*)"'
)


def main():
    source = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_SOURCE
    if not os.path.isfile(source):
        sys.exit(f"::error::source not found: {source}")

    with open(source, encoding="utf-8-sig") as f:
        text = f.read()

    match = VERSION_PATTERN.search(text)
    if not match:
        sys.exit(f"::error::PluginVersion constant not found in {source}")

    print(match.group(1))


if __name__ == "__main__":
    main()
