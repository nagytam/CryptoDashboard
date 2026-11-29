Feature: AI model status
  The assistant answers with an AI model, and the status page shows what is ready and what is still to do.

  Scenario: The status page shows the activation checklist
    Given I open the page "ai-model"
    Then I see the page heading "AI model"
    And I see the section "Activation checklist"
