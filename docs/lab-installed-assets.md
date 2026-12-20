# Local asset installation in Lab

I keep the local assets, index and SQL data out of Git. I used AI assistance for implementation, tests and documentation. The optional wwwroot/lab-assets.manifest contains one UTF-8 line per installed substitute, with a relative assets path, a short origin label and its SHA-256 separated by tabs. The index is loaded on startup. It does not select content. If a file still matches, static GET and HEAD responses retain X-CityVille-Asset and no-store. An original replacing the copy takes priority when its bytes differ.

When importing, compare first, install missing files only and record hashes. Never unpack over a running installation. Verify in an isolated deployment and back up SQL before rollout. Retain existing asset sources, credits and licenses.
The XML repair pass excludes matching installed copies from the original file list. This preserves the verified orientation and animation choices. A changed file participates again at the next startup.
