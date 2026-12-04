Feature: Crypto tax
  The crypto tax page summarises how each country treats a private investor's crypto gains.

  Scenario: Choosing a country shows its summary and its official source
    Given I open the page "crypto-tax"
    Then I see the page heading "Crypto tax"
    When I choose "Germany" in the list with id "tax-country"
    Then I see the text "Taxed in some cases"
    And I see the link "Federal Ministry of Finance"
