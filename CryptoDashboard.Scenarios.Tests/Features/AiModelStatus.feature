Feature: AI model
  The assistant answers with a model the visitor chooses: a model in the browser, or an OpenAI-compatible endpoint.

  Scenario: The AI model page offers the browser model and the endpoint
    Given I open the page "ai-model"
    Then I see the page heading "AI model"
    And I see the section "Browser model"
    And I see the section "OpenAI-compatible endpoint"
