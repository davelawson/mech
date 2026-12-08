"""Navigation regressions for documentation routes and compatibility-index enforcement."""
from importlib.util import module_from_spec, spec_from_file_location
import json
from pathlib import Path
import tempfile
import unittest

spec = spec_from_file_location("check_context", Path(__file__).with_name("check-context.py"))
checker = module_from_spec(spec)
spec.loader.exec_module(checker)


class DocumentationRoutingTests(unittest.TestCase):
    def check_files(self, files):
        with tempfile.TemporaryDirectory(prefix="mech-doc-routing-") as directory:
            root = Path(directory)
            files = {
                "docs/tools/context-budgets.json": json.dumps({
                    "default_words": 2000,
                    "file_limits": {},
                    "compatibility_indexes": ["docs/design.md"],
                }),
                "docs/design.md": "# Legacy campaign index\n",
                "docs/campaign/rules.md": "# Rules\n",
                **files,
            }
            for name, body in files.items():
                path = root / name
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text(body)
            errors, _ = checker.check(root)
            return errors

    def test_canonical_links_pass(self):
        self.assertEqual([], self.check_files({
            "docs/README.md": "# Tasks\n\n[Rules](campaign/rules.md#rules)\n",
        }))

    def test_ordinary_compatibility_link_is_rejected(self):
        errors = self.check_files({"docs/ui/screen.md": "# UI\n\n[Rules](../design.md)\n"})
        self.assertTrue(any("compatibility index" in error for error in errors), errors)

    def test_encoded_relative_compatibility_link_is_rejected(self):
        errors = self.check_files({"docs/ui/screen.md": "# UI\n\n[Rules](../campaign/../%64esign.md)\n"})
        self.assertTrue(any("compatibility index" in error for error in errors), errors)

    def test_reference_definition_is_checked(self):
        errors = self.check_files({"docs/ui/screen.md": "# UI\n\n[Rules][old]\n\n[old]: ../design.md\n"})
        self.assertTrue(any("compatibility index" in error for error in errors), errors)

    def test_marked_task_index_catalog_is_allowed(self):
        self.assertEqual([], self.check_files({
            "docs/README.md": "# Tasks\n\n<!-- compatibility-index-catalog -->\n[Old index](design.md)\n",
        }))

    def test_unmarked_task_index_link_is_rejected(self):
        errors = self.check_files({"docs/README.md": "# Tasks\n\n[Old index](design.md)\n"})
        self.assertTrue(any("compatibility index" in error for error in errors), errors)

    def test_catalog_does_not_allow_same_link_in_normal_content(self):
        errors = self.check_files({
            "docs/README.md": "# Tasks\n\n[Normal link](design.md)\n\n<!-- compatibility-index-catalog -->\n[Old index](design.md)\n",
        })
        self.assertTrue(any("compatibility index" in error for error in errors), errors)

    def test_marker_in_other_pages_does_not_allow_compatibility_links(self):
        errors = self.check_files({
            "docs/ui/screen.md": "# UI\n\n<!-- compatibility-index-catalog -->\n[Old index](../design.md)\n",
        })
        self.assertTrue(any("compatibility index" in error for error in errors), errors)

    def test_code_examples_do_not_create_navigation_edges(self):
        self.assertEqual([], self.check_files({
            "docs/ui/screen.md": "# UI\n\n```md\n[Old example](../design.md)\n```\n",
        }))

    def test_missing_source_entrypoint_is_rejected(self):
        errors = self.check_files({"docs/README.md": "# Tasks\n\n[Code](../Scripts/Missing.cs)\n"})
        self.assertTrue(any("missing entry-point file" in error for error in errors), errors)

    def test_existing_source_entrypoint_passes(self):
        self.assertEqual([], self.check_files({
            "docs/README.md": "# Tasks\n\n[Code](../Scripts/Present.cs)\n",
            "Scripts/Present.cs": "// Entry point fixture.\n",
        }))

    def test_task_index_columns_stay_aligned(self):
        errors = self.check_files({
            "docs/README.md": "# Tasks\n\n| Task | Source |\n| --- | --- |\n| Example | Docs and code merged | Extra cell |\n",
        })
        self.assertTrue(any("column counts" in error for error in errors), errors)


if __name__ == "__main__":
    unittest.main()
