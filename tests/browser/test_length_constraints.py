"""Exercise length constraints through the real Razor UI and its Playground host."""

import json
import os
import unittest
from urllib.parse import quote
from uuid import uuid4

from playwright.sync_api import sync_playwright


class LengthConstraintBrowserTests(unittest.TestCase):
    """Verify numeric constraints survive editing, host save, and reloading."""

    @classmethod
    def setUpClass(cls):
        cls.playwright = sync_playwright().start()
        cls.browser = cls.playwright.chromium.launch(
            executable_path=os.environ.get("CHROMIUM_PATH") or None, headless=True
        )
        cls.base_url = os.environ.get("BUTTERMORPH_TEST_URL", "http://127.0.0.1:3000").rstrip("/")

    @classmethod
    def tearDownClass(cls):
        cls.browser.close()
        cls.playwright.stop()

    def setUp(self):
        self.context = self.browser.new_context()
        self.page = self.context.new_page()
        self.page.set_default_timeout(10000)
        self.context_key = "ec338-" + uuid4().hex

    def tearDown(self):
        self.context.close()

    def open_designer(self, designer):
        self.designer_url = (
            f"{self.base_url}/buttermorph/{designer}/designer?context={quote(self.context_key)}"
        )
        self.page.goto(self.designer_url)

    def payload_field(self):
        self.open_designer("payload-schema")
        field = self.page.locator("#schema-root-fields > .schema-field").first
        field.locator(".field-name-input").fill("code")
        return field

    def metadata_field(self, array=False):
        self.open_designer("metadata-fields")
        self.page.locator("#metadata-data-type").select_option("array" if array else "object")
        if array:
            self.page.locator("#metadata-array-item-type").select_option("object")
        button = "array-object" if array else "object"
        self.page.locator(f"[data-metadata-add-{button}-field]").click()
        container = "#metadata-array-object-fields" if array else "#metadata-object-fields"
        field = self.page.locator(f"{container} > .metadata-definition-row").first
        field.locator(".field-name-input").fill("code")
        return field

    def set_lengths(self, field, minimum="0", maximum="12"):
        field.locator(".field-validation-btn").click()
        self.page.locator('#field-validation-fields [data-key="minLength"]').fill(minimum)
        self.page.locator('#field-validation-fields [data-key="maxLength"]').fill(maximum)
        self.page.locator('#field-validation-fields [data-key="pattern"]').fill("00123")
        self.page.locator("#save-field-validation-btn").click()

    def assert_lengths(self, definition):
        # bool is an int subclass in Python, so require the exact numeric type.
        self.assertIs(type(definition["minLength"]), int)
        self.assertIs(type(definition["maxLength"]), int)
        self.assertEqual(0, definition["minLength"])
        self.assertEqual(12, definition["maxLength"])
        self.assertEqual("00123", definition["pattern"])

    def assert_zero_reopens(self, field):
        field.locator(".field-validation-btn").click()
        self.assertEqual("0", self.page.locator('[data-key="minLength"]').input_value())
        self.page.locator("#save-field-validation-btn").click()

    def save(self, payload=False):
        if not payload:
            self.page.locator("#metadata-applies-schema").check()
        prefix = "Schema" if payload else "Input."
        self.page.locator(f'[name="{prefix}Key"]').fill(self.context_key)
        self.page.locator(f'[name="{prefix}Name"]').fill("Length constraint regression")
        self.page.locator(f'[name="{prefix}Version"]').fill("1.0.0")
        with self.page.expect_response(lambda response: response.request.method == "POST") as response:
            self.page.locator('button[type="submit"]').click()
        self.assertEqual(200, response.value.status)
        self.page.wait_for_load_state()
        self.page.wait_for_function("document.body.dataset.schemaHostSaveCompleted === 'true'")
        stored = self.page.request.get(f"{self.base_url}/playground/schemas/{self.context_key}")
        self.assertEqual(200, stored.status)
        return stored.json()

    def test_payload_save_and_reload(self):
        field = self.payload_field()
        self.set_lengths(field)
        self.assert_zero_reopens(field)
        self.assertTrue(self.page.evaluate("window.ButterMorphPayloadSchemaSync()"))
        self.assert_lengths(json.loads(self.page.locator("#payload-schema-json").input_value())["properties"]["code"])
        stored = self.save(payload=True)
        self.assert_lengths(json.loads(stored["jsonSchema"])["properties"]["code"])
        self.page.goto(self.designer_url)
        self.assert_zero_reopens(self.page.locator("#schema-root-fields > .schema-field").first)
        self.page.evaluate("window.ButterMorphPayloadSchemaSync()")
        self.assert_lengths(json.loads(self.page.locator("#payload-schema-json").input_value())["properties"]["code"])

    def test_schema_type_object_uses_numeric_lengths(self):
        self.open_designer("schema-types")
        self.page.locator("#type-base-select").select_option("object")
        if self.page.locator("#schema-root-fields > .schema-field").count() == 0:
            self.page.locator("#add-root-field").click()
        field = self.page.locator("#schema-root-fields > .schema-field").first
        field.locator(".field-name-input").fill("code")
        self.set_lengths(field)
        self.assert_zero_reopens(field)
        self.assertTrue(self.page.evaluate("window.ButterMorphPayloadSchemaSync()"))
        self.assert_lengths(json.loads(self.page.locator("#payload-schema-json").input_value())["properties"]["code"])

    def test_legacy_payload_import_normalizes_nested_lengths(self):
        self.payload_field()
        schema = {"type": "object", "properties": {
            "nested": {"type": "object", "properties": {
                "code": {"type": "string", "minLength": "0", "maxLength": "12", "pattern": "00123"}
            }},
            "items": {"type": "array", "items": {"type": "object", "properties": {
                "code": {"type": "string", "minLength": "0", "maxLength": "12", "pattern": "00123"}
            }}}
        }}
        self.page.evaluate("text => window.ButterMorphPayloadSchemaImport(text)", json.dumps(schema))
        self.assertTrue(self.page.evaluate("window.ButterMorphPayloadSchemaSync()"))
        exported = json.loads(self.page.locator("#payload-schema-json").input_value())
        self.assert_lengths(exported["properties"]["nested"]["properties"]["code"])
        self.assert_lengths(exported["properties"]["items"]["items"]["properties"]["code"])

    def test_legacy_metadata_hydration_normalizes_nested_lengths(self):
        for kind in ("object", "array"):
            with self.subTest(kind=kind):
                self.context_key = "ec338-" + uuid4().hex
                structure = {"type": "object", "properties": {
                    "code": {"type": "string", "minLength": "0", "maxLength": "12", "pattern": "00123"}
                }}
                definition = {"key": self.context_key, "name": "Legacy lengths", "version": "1.0.0",
                              "dataType": kind, "appliesTo": ["Schema"], "isActive": True}
                if kind == "object":
                    definition["childrenDefinition"] = structure
                else:
                    definition["arrayItemDataType"] = "object"
                    definition["arrayItemDefinition"] = structure
                response = self.page.request.post(
                    f"{self.base_url}/playground/schema-items/{self.context_key}",
                    data={"kind": "field", "jsonSchema": json.dumps(definition)}
                )
                self.assertEqual(200, response.status)
                self.open_designer("metadata-fields")
                hidden = "#metadata-children-definition-json" if kind == "object" else "#metadata-array-item-definition-json"
                self.assert_lengths(json.loads(self.page.locator(hidden).input_value())["properties"]["code"])
                stored = self.save()
                key = "childrenDefinitionJson" if kind == "object" else "arrayItemDefinitionJson"
                self.assert_lengths(json.loads(stored[key])["properties"]["code"])

    def metadata_roundtrip(self, array):
        field = self.metadata_field(array)
        self.set_lengths(field)
        self.assert_zero_reopens(field)
        stored = self.save()
        key = "arrayItemDefinitionJson" if array else "childrenDefinitionJson"
        self.assert_lengths(json.loads(stored[key])["properties"]["code"])
        self.page.goto(self.designer_url)
        container = "#metadata-array-object-fields" if array else "#metadata-object-fields"
        self.assert_zero_reopens(self.page.locator(f"{container} > .metadata-definition-row").first)
        hidden = "#metadata-array-item-definition-json" if array else "#metadata-children-definition-json"
        self.assert_lengths(json.loads(self.page.locator(hidden).input_value())["properties"]["code"])

    def test_metadata_object_save_and_reload(self):
        self.metadata_roundtrip(False)

    def test_metadata_array_save_and_reload(self):
        self.metadata_roundtrip(True)

    def test_scalar_metadata_save_and_reload(self):
        self.open_designer("metadata-fields")
        self.page.locator("#metadata-data-type").select_option("string")
        self.page.locator('[name="Input.MinLength"]').fill("0")
        self.page.locator('[name="Input.MaxLength"]').fill("12")
        self.page.locator('[name="Input.Pattern"]').fill("00123")
        stored = self.save()
        self.assert_lengths(json.loads(stored["validationJson"]))
        self.assert_lengths(json.loads(stored["jsonSchema"])["validation"])
        self.page.goto(self.designer_url)
        self.assertEqual("0", self.page.locator('[name="Input.MinLength"]').input_value())
        self.assertEqual("12", self.page.locator('[name="Input.MaxLength"]').input_value())

    def rejects_invalid_lengths(self, field):
        self.set_lengths(field)
        for invalid in ("-1", "1.5", "2147483648"):
            with self.subTest(value=invalid):
                field.locator(".field-validation-btn").click()
                self.page.locator('[data-key="minLength"]').fill(invalid)
                self.page.locator("#save-field-validation-btn").click()
                self.assertIn("show", self.page.locator("#field-validation-modal").get_attribute("class"))
                self.assert_lengths(json.loads(field.get_attribute("data-validation")))
                self.page.locator('[data-modal-close="field-validation-modal"]').last.click()

    def test_payload_rejects_invalid_lengths(self):
        self.rejects_invalid_lengths(self.payload_field())

    def test_metadata_rejects_invalid_lengths(self):
        self.rejects_invalid_lengths(self.metadata_field())

    def test_empty_lengths_remain_optional(self):
        field = self.payload_field()
        self.set_lengths(field, "", "")
        self.page.evaluate("window.ButterMorphPayloadSchemaSync()")
        definition = json.loads(self.page.locator("#payload-schema-json").input_value())["properties"]["code"]
        self.assertNotIn("minLength", definition)
        self.assertNotIn("maxLength", definition)
        self.assertEqual("00123", definition["pattern"])


if __name__ == "__main__":
    unittest.main(verbosity=2)
