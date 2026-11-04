using InsuranceClaims.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace InsuranceClaims.Helpers
{
    internal class ClaimValidatorHelper
    {
        public static List<FieldSpec> Missing(ClaimDraft draft) =>
        draft.Type is null
            ? []
            : ClaimSchemasHelper.For(draft.Type.Value)
                .Where(s => s.Required && !draft.Has(s.Name))
                .ToList();

        public static bool IsComplete(ClaimDraft draft) =>
            draft.Type is not null && Missing(draft).Count == 0;
    }
}
