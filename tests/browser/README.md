# Length constraint browser regression

These tests use real Chromium against the local ButterMorph Playground. They check numeric length constraints, zero, optional values, legacy imports, invalid values, and save/reload through the Playground host. They do not constitute KnOwl database integration or independent QA.

Install the Python dependencies and Chromium once:

```sh
python -m pip install -r tests/browser/requirements.txt
python -m playwright install chromium
```

Start the Playground in a separate terminal:

```sh
dotnet run --project samples/ButterMorph.Playground --urls http://127.0.0.1:3000
```

Run from the repository root:

```sh
python -m unittest discover -s tests/browser -v
```

`BUTTERMORPH_TEST_URL` overrides the local URL. `CHROMIUM_PATH` selects an existing Chromium executable. Tests save uniquely named fixtures to the Playground's in-memory store; stopping that test instance removes them.
